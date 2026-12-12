using System.Security.Claims;
using System.Security.Cryptography;
using HisobPro.Domain.Emuns;
using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses")]
public sealed class BusinessesController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    private static readonly PasswordHasher<Business> InviteHasher = new();

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var userId = CurrentUserId();
        var items = await db.BusinessMembers.AsNoTracking()
            .Where(x => x.UserId == userId && x.IsActive && x.Business!.IsActive)
            .Select(x => new BusinessSummary(x.BusinessId, x.Business!.Name, x.Business.CurrencyCode, x.Role))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("{businessId:guid}")]
    public async Task<IActionResult> Get(Guid businessId, CancellationToken ct)
    {
        if (await access.GetBusinessRoleAsync(User, businessId, ct) is null) return Forbid();
        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new BusinessProfileResponse(x.Id, x.Name, x.CurrencyCode, x.Address, x.PhoneNumber))
            .SingleOrDefaultAsync(ct);
        return business is null ? NotFound() : Ok(business);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateBusinessRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160 ||
            !IsCurrencyCode(request.CurrencyCode))
            return BadRequest(new { error = "Provide a business name and a three-letter currency code." });
        if (request.InitialBalance < 0 || request.InitialBalance > 9999999999999999.99m ||
            decimal.Round(request.InitialBalance, 2) != request.InitialBalance ||
            request.InitialBalanceLocation is not ("Cash" or "Bank"))
            return BadRequest(new { error = "Укажите начальную сумму не меньше нуля, не более двух знаков после запятой и выберите кассу или банк." });

        var userId = CurrentUserId();
        var business = new Business
        {
            Name = request.Name.Trim(),
            OwnerId = userId,
            Address = CleanOptional(request.Address, 300),
            PhoneNumber = CleanOptional(request.PhoneNumber, 32),
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            InitialCashBalance = request.InitialBalanceLocation == "Cash" ? request.InitialBalance : 0m,
            InitialBankBalance = request.InitialBalanceLocation == "Bank" ? request.InitialBalance : 0m
        };
        var inviteCode = GenerateInviteCode();
        business.InviteCodeHash = InviteHasher.HashPassword(business, inviteCode);
        business.InviteCodeExpiresAt = DateTimeOffset.UtcNow.AddDays(2);

        var branch = new Branch
        {
            BusinessId = business.Id,
            Name = "Главный филиал",
            Type = BranchType.Retail,
            Address = business.Address,
            PhoneNumber = business.PhoneNumber
        };
        var warehouse = new Branch
        {
            BusinessId = business.Id,
            Name = "Центральный склад",
            Type = BranchType.CentralWarehouse,
            Address = business.Address,
            PhoneNumber = business.PhoneNumber
        };
        db.Businesses.Add(business);
        db.BusinessMembers.Add(new BusinessMember { BusinessId = business.Id, UserId = userId, Role = BusinessRole.Owner });
        db.Branches.Add(branch);
        db.Branches.Add(warehouse);
        db.BranchMembers.Add(new BranchMember
        {
            BranchId = branch.Id,
            UserId = userId,
            Role = BranchRole.BranchManager
        });
        db.BranchMembers.Add(new BranchMember
        {
            BranchId = warehouse.Id,
            UserId = userId,
            Role = BranchRole.BranchManager
        });
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(List), new { id = business.Id },
            new CreatedBusinessResponse(business.Id, business.Name, business.CurrencyCode, branch.Id, warehouse.Id, inviteCode, business.InviteCodeExpiresAt!.Value));
    }

    [HttpPost("join")]
    [EnableRateLimiting("invite")]
    public async Task<IActionResult> Join(JoinBusinessRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.InviteCode) || request.InviteCode.Length != 8 ||
            request.InviteCode.Any(c => !char.IsAsciiDigit(c)))
            return BadRequest(new { error = "Invalid or expired invitation code." });

        var business = await db.Businesses.SingleOrDefaultAsync(x => x.Id == request.BusinessId && x.IsActive, ct);
        if (business?.InviteCodeHash is null || business.InviteCodeExpiresAt <= DateTimeOffset.UtcNow ||
            InviteHasher.VerifyHashedPassword(business, business.InviteCodeHash, request.InviteCode) == PasswordVerificationResult.Failed)
            return BadRequest(new { error = "Invalid or expired invitation code." });

        var userId = CurrentUserId();
        if (await db.BusinessMembers.AnyAsync(x => x.BusinessId == business.Id && x.UserId == userId, ct))
            return Conflict(new { error = "You are already a member of this business." });

        db.BusinessMembers.Add(new BusinessMember { BusinessId = business.Id, UserId = userId, Role = BusinessRole.Employee });
        await db.SaveChangesAsync(ct);
        return Ok(new BusinessSummary(business.Id, business.Name, business.CurrencyCode, BusinessRole.Employee));
    }

    [HttpPost("{businessId:guid}/invite-code")]
    public async Task<IActionResult> RegenerateInvite(Guid businessId, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        var business = await db.Businesses.SingleOrDefaultAsync(x => x.Id == businessId && x.IsActive, ct);
        if (business is null) return NotFound();

        var code = GenerateInviteCode();
        business.InviteCodeHash = InviteHasher.HashPassword(business, code);
        business.InviteCodeExpiresAt = DateTimeOffset.UtcNow.AddDays(2);
        await db.SaveChangesAsync(ct);
        return Ok(new InviteCodeResponse(code, business.InviteCodeExpiresAt.Value));
    }

    [HttpPut("{businessId:guid}")]
    public async Task<IActionResult> Update(Guid businessId, UpdateBusinessRequest request, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160 ||
            !IsCurrencyCode(request.CurrencyCode))
            return BadRequest(new { error = "Provide a business name and a three-letter currency code." });

        var business = await db.Businesses.SingleOrDefaultAsync(x => x.Id == businessId && x.IsActive, ct);
        if (business is null) return NotFound();
        business.Name = request.Name.Trim();
        business.Address = CleanOptional(request.Address, 300);
        business.PhoneNumber = CleanOptional(request.PhoneNumber, 32);
        business.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        await db.SaveChangesAsync(ct);
        return Ok(new BusinessSummary(business.Id, business.Name, business.CurrencyCode,
            (await access.GetBusinessRoleAsync(User, businessId, ct))!.Value));
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated identity has no user identifier.");

    private static string GenerateInviteCode() => RandomNumberGenerator.GetInt32(0, 100_000_000).ToString("D8");
    private static bool IsCurrencyCode(string? code) => code is { Length: 3 } && code.All(char.IsAsciiLetter);
    private static string? CleanOptional(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, maxLength)];
}

public sealed record CreateBusinessRequest(string Name, string CurrencyCode = "TJS", string? Address = null,
    string? PhoneNumber = null, decimal InitialBalance = 0m, string InitialBalanceLocation = "Bank");
public sealed record JoinBusinessRequest(Guid BusinessId, string InviteCode);
public sealed record BusinessSummary(Guid Id, string Name, string CurrencyCode, BusinessRole Role);
public sealed record CreatedBusinessResponse(Guid Id, string Name, string CurrencyCode, Guid MainBranchId,
    Guid CentralWarehouseId, string InviteCode, DateTimeOffset InviteCodeExpiresAt);
public sealed record InviteCodeResponse(string InviteCode, DateTimeOffset ExpiresAt);
public sealed record UpdateBusinessRequest(string Name, string CurrencyCode, string? Address = null, string? PhoneNumber = null);
public sealed record BusinessProfileResponse(Guid Id, string Name, string CurrencyCode, string? Address, string? PhoneNumber);
