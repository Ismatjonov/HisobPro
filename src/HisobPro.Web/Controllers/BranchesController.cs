using System.Security.Claims;
using HisobPro.Domain.Emuns;
using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/branches")]
public sealed class BranchesController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, CancellationToken ct)
    {
        var role = await access.GetBusinessRoleAsync(User, businessId, ct);
        if (role is null) return Forbid();

        var query = db.Branches.AsNoTracking().Where(x => x.BusinessId == businessId && x.IsActive);
        if (role == BusinessRole.Employee)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            query = query.Where(x => x.Members.Any(m => m.UserId == userId && m.IsActive));
        }

        return Ok(await query.OrderBy(x => x.Name)
            .Select(x => new BranchResponse(x.Id, x.Name, x.Type, x.Address, x.PhoneNumber, x.IsActive))
            .ToListAsync(ct));
    }

    [HttpGet("{branchId:guid}/permissions")]
    public async Task<IActionResult> Permissions(Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await access.CanAccessBranchAsync(User, businessId, branchId, ct)) return Forbid();
        return Ok(new BranchPermissionResponse(
            await access.CanManageBranchAsync(User, businessId, branchId, ct),
            await access.CanManageInventoryAsync(User, businessId, branchId, ct),
            await access.CanSellAsync(User, businessId, branchId, ct),
            await access.CanManageCatalogAsync(User, businessId, ct)));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid businessId, CreateBranchRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160 || !Enum.IsDefined(request.Type))
            return BadRequest(new { error = "Branch name is required and must be at most 160 characters." });

        var business = await db.Businesses.SingleOrDefaultAsync(x => x.Id == businessId && x.IsActive, ct);
        if (business is null) return NotFound();

        var branch = new Branch
        {
            BusinessId = businessId,
            Name = request.Name.Trim(),
            Type = request.Type,
            Address = TrimToNull(request.Address, 300),
            PhoneNumber = TrimToNull(request.PhoneNumber, 32)
        };
        db.Branches.Add(branch);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { error = "A branch with this name already exists in the business." }); }
        return CreatedAtAction(nameof(List), new { businessId }, new BranchResponse(branch.Id, branch.Name, branch.Type, branch.Address, branch.PhoneNumber, branch.IsActive));
    }

    [HttpPut("{branchId:guid}")]
    public async Task<IActionResult> Update(Guid businessId, Guid branchId, UpdateBranchRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBranchAsync(User, businessId, branchId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160)
            return BadRequest(new { error = "Branch name is required and must be at most 160 characters." });

        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == branchId && x.BusinessId == businessId && x.IsActive, ct);
        if (branch is null) return NotFound();
        branch.Name = request.Name.Trim();
        branch.Address = TrimToNull(request.Address, 300);
        branch.PhoneNumber = TrimToNull(request.PhoneNumber, 32);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { error = "A branch with this name already exists in the business." }); }
        return Ok(new BranchResponse(branch.Id, branch.Name, branch.Type, branch.Address, branch.PhoneNumber, branch.IsActive));
    }

    [HttpDelete("{branchId:guid}")]
    public async Task<IActionResult> Deactivate(Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await access.CanManageBranchAsync(User, businessId, branchId, ct)) return Forbid();
        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == branchId && x.BusinessId == businessId && x.IsActive, ct);
        if (branch is null) return NotFound();
        branch.IsActive = false;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("{branchId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> AssignMember(Guid businessId, Guid branchId, Guid userId, AssignBranchRoleRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBranchAsync(User, businessId, branchId, ct)) return Forbid();
        if (!Enum.IsDefined(request.Role)) return BadRequest(new { error = "Unknown branch role." });

        var belongs = await db.BusinessMembers.AnyAsync(
            x => x.BusinessId == businessId && x.UserId == userId.ToString() && x.IsActive, ct);
        var branch = await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId && x.IsActive, ct);
        var userExists = await db.Users.AnyAsync(x => x.Id == userId, ct);
        if (!belongs || !branch || !userExists) return NotFound();

        var member = await db.BranchMembers.SingleOrDefaultAsync(x => x.BranchId == branchId && x.UserId == userId.ToString(), ct);
        if (member is null)
        {
            member = new BranchMember { BranchId = branchId, UserId = userId.ToString(), Role = request.Role };
            db.BranchMembers.Add(member);
        }
        else
        {
            member.Role = request.Role;
            member.IsActive = true;
        }

        await db.SaveChangesAsync(ct);
        return Ok(new { member.BranchId, member.UserId, member.Role, member.IsActive });
    }

    [HttpDelete("{branchId:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid businessId, Guid branchId, Guid userId, CancellationToken ct)
    {
        if (!await access.CanManageBranchAsync(User, businessId, branchId, ct)) return Forbid();
        var member = await db.BranchMembers.SingleOrDefaultAsync(x => x.BranchId == branchId &&
            x.UserId == userId.ToString() && x.Branch!.BusinessId == businessId && x.IsActive, ct);
        if (member is null) return NotFound();
        member.IsActive = false;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string? TrimToNull(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, maxLength)];
}

public sealed record CreateBranchRequest(string Name, BranchType Type = BranchType.Retail, string? Address = null, string? PhoneNumber = null);
public sealed record UpdateBranchRequest(string Name, string? Address = null, string? PhoneNumber = null);
public sealed record AssignBranchRoleRequest(BranchRole Role);
public sealed record BranchResponse(Guid Id, string Name, BranchType Type, string? Address, string? PhoneNumber, bool IsActive);
public sealed record BranchPermissionResponse(bool CanManageBranch, bool CanManageInventory, bool CanSell, bool CanManageCatalog);
