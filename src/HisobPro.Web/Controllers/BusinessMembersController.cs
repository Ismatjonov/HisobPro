using System.Data;
using System.Net.Mail;
using System.Text;
using HisobPro.Domain.Emuns;
using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using HisobPro.Infrastructure.Identity;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/members")]
public sealed class BusinessMembersController(ApplicationDbContext db, TenantAccessService access,
    UserManager<ApplicationUser> users, IEmailSender<ApplicationUser> emailSender) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(Guid businessId, CreateEmployeeRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 160 ||
            !MailAddress.TryCreate(request.Email, out _) ||
            request.Role is not (BusinessRole.Employee or BusinessRole.Admin or BusinessRole.Accountant or BusinessRole.Manager) ||
            string.IsNullOrWhiteSpace(request.TemporaryPassword) || request.TemporaryPassword.Length is < 8 or > 128 ||
            request.BranchId.HasValue && !Enum.IsDefined(request.BranchRole))
            return BadRequest(new { error = "Проверьте имя, почту, временный пароль, роль и доступ к филиалу." });

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            FullName = request.FullName.Trim()
        };
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await users.CreateAsync(user, request.TemporaryPassword);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(x => x.Description) });

        db.BusinessMembers.Add(new BusinessMember { BusinessId = businessId, UserId = user.Id.ToString(), Role = request.Role });
        if (request.BranchId.HasValue)
        {
            var branchExists = await db.Branches.AnyAsync(x => x.Id == request.BranchId && x.BusinessId == businessId && x.IsActive, ct);
            if (!branchExists)
            {
                await users.DeleteAsync(user);
                return NotFound(new { error = "Выбранный филиал не найден." });
            }
            db.BranchMembers.Add(new BranchMember
            {
                BranchId = request.BranchId.Value,
                UserId = user.Id.ToString(),
                Role = request.BranchRole
            });
        }
        try
        {
            await db.SaveChangesAsync(ct);
            var confirmationRequired = users.Options.SignIn.RequireConfirmedEmail;
            if (confirmationRequired)
            {
                var token = await users.GenerateEmailConfirmationTokenAsync(user);
                var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var link = $"{Request.Scheme}://{Request.Host}/api/auth/confirmEmail?userId={user.Id}&code={code}";
                await emailSender.SendConfirmationLinkAsync(user, user.Email!, link);
            }
            await transaction.CommitAsync(ct);
            return CreatedAtAction(nameof(List), new { businessId },
                new CreatedEmployeeResponse(user.Id, user.FullName, user.Email!, request.Role, confirmationRequired));
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or System.Net.Mail.SmtpException)
        {
            await transaction.RollbackAsync(ct);
            return Conflict(new { error = "Не удалось создать сотрудника. Проверьте почту и почтовые настройки." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, CancellationToken ct)
    {
        if (await access.GetBusinessRoleAsync(User, businessId, ct) is null) return Forbid();
        var members = await db.BusinessMembers.AsNoTracking()
            .Where(x => x.BusinessId == businessId)
            .ToListAsync(ct);
        var userIds = members.Select(x => Guid.TryParse(x.UserId, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty).Distinct().ToArray();
        var users = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id.ToString(), ct);
        var memberUserIds = userIds.Select(x => x.ToString()).ToArray();
        var branchRoles = await db.BranchMembers.AsNoTracking()
            .Where(x => memberUserIds.Contains(x.UserId) && x.Branch!.BusinessId == businessId)
            .Select(x => new { x.UserId, x.BranchId, BranchName = x.Branch!.Name, x.Role, x.IsActive })
            .ToListAsync(ct);
        var rolesByUser = branchRoles.GroupBy(x => x.UserId).ToDictionary(g => g.Key,
            g => (IReadOnlyList<EmployeeBranchAccess>)g.Select(x => new EmployeeBranchAccess(x.BranchId, x.BranchName, x.Role, x.IsActive)).ToArray());
        var response = members.Select(member => users.TryGetValue(member.UserId, out var user)
                ? new BusinessMemberResponse(member.UserId, user.FullName, user.Email, member.Role, member.IsActive, member.CreatedAt, rolesByUser.GetValueOrDefault(member.UserId) ?? Array.Empty<EmployeeBranchAccess>())
                : new BusinessMemberResponse(member.UserId, "", null, member.Role, member.IsActive, member.CreatedAt, rolesByUser.GetValueOrDefault(member.UserId) ?? Array.Empty<EmployeeBranchAccess>()))
            .OrderBy(x => x.FullName).ToList();
        return Ok(response);
    }

    [HttpPut("{userId:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid businessId, Guid userId, ChangeBusinessRoleRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        if (!Enum.IsDefined(request.Role) || request.Role == BusinessRole.Owner)
            return BadRequest(new { error = "The requested business role is invalid." });

        var member = await db.BusinessMembers.SingleOrDefaultAsync(
            x => x.BusinessId == businessId && x.UserId == userId.ToString() && x.IsActive, ct);
        if (member is null) return NotFound();
        member.Role = request.Role;
        await db.SaveChangesAsync(ct);
        return Ok(new { member.UserId, member.Role });
    }

    [HttpPut("{userId:guid}")]
    public async Task<IActionResult> UpdateProfile(Guid businessId, Guid userId, UpdateEmployeeRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 160)
            return BadRequest(new { error = "Имя обязательно и должно содержать не более 160 символов." });
        var member = await db.BusinessMembers.SingleOrDefaultAsync(
            x => x.BusinessId == businessId && x.UserId == userId.ToString() && x.IsActive, ct);
        if (member is null) return NotFound();
        if (member.Role == BusinessRole.Owner) return Conflict(new { error = "Данные владельца изменяются в его профиле." });
        var employee = await users.FindByIdAsync(userId.ToString());
        if (employee is null) return NotFound();
        employee.FullName = request.FullName.Trim();
        var result = await users.UpdateAsync(employee);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return Ok(new { employee.Id, employee.FullName, employee.Email });
    }

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Deactivate(Guid businessId, Guid userId, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        var member = await db.BusinessMembers.SingleOrDefaultAsync(
            x => x.BusinessId == businessId && x.UserId == userId.ToString() && x.IsActive, ct);
        if (member is null) return NotFound();
        if (member.Role == BusinessRole.Owner) return Conflict(new { error = "Transfer ownership before deactivating the owner." });

        member.IsActive = false;
        var branchMemberships = await db.BranchMembers
            .Where(x => x.UserId == member.UserId && x.Branch.BusinessId == businessId && x.IsActive)
            .ToListAsync(ct);
        foreach (var branchMember in branchMemberships) branchMember.IsActive = false;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public sealed record ChangeBusinessRoleRequest(BusinessRole Role);
public sealed record UpdateEmployeeRequest(string FullName);
public sealed record CreateEmployeeRequest(string FullName, string Email, string TemporaryPassword,
    BusinessRole Role, Guid? BranchId = null, BranchRole BranchRole = BranchRole.SalesOperator);
public sealed record CreatedEmployeeResponse(Guid Id, string FullName, string Email, BusinessRole Role, bool EmailConfirmationRequired);
public sealed record BusinessMemberResponse(string UserId, string FullName, string? Email,
    BusinessRole Role, bool IsActive, DateTimeOffset JoinedAt, IReadOnlyList<EmployeeBranchAccess> BranchAccess);
public sealed record EmployeeBranchAccess(Guid BranchId, string BranchName, BranchRole Role, bool IsActive);
