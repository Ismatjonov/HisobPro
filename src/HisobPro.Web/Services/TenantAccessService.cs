using System.Security.Claims;
using HisobPro.Domain.Emuns;
using HisobPro.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Services;

public sealed class TenantAccessService(ApplicationDbContext db)
{
    public async Task<BusinessRole?> GetBusinessRoleAsync(ClaimsPrincipal user, Guid businessId, CancellationToken ct)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return null;

        return await db.BusinessMembers
            .Where(x => x.BusinessId == businessId && x.UserId == userId && x.IsActive && x.Business!.IsActive)
            .Select(x => (BusinessRole?)x.Role)
            .SingleOrDefaultAsync(ct);
    }

    public async Task<bool> CanAccessBranchAsync(ClaimsPrincipal user, Guid businessId, Guid branchId, CancellationToken ct)
    {
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is null) return false;

        var branchBelongsToBusiness = await db.Branches.AnyAsync(
            x => x.Id == branchId && x.BusinessId == businessId && x.IsActive, ct);
        if (!branchBelongsToBusiness) return false;

        if (role != BusinessRole.Employee) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive, ct);
    }

    public async Task<bool> CanViewBranchHistoryAsync(ClaimsPrincipal user, Guid businessId, Guid branchId, CancellationToken ct)
    {
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is null) return false;
        var branchBelongsToBusiness = await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId, ct);
        if (!branchBelongsToBusiness) return false;
        if (role != BusinessRole.Employee) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive, ct);
    }

    public async Task<bool> CanManageBusinessAsync(ClaimsPrincipal user, Guid businessId, CancellationToken ct)
    {
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        return role is BusinessRole.Owner or BusinessRole.Admin;
    }

    public async Task<bool> CanManageCatalogAsync(ClaimsPrincipal user, Guid businessId, CancellationToken ct)
    {
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        return role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Manager;
    }

    public async Task<bool> CanManageBranchAsync(ClaimsPrincipal user, Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await CanAccessBranchAsync(user, businessId, branchId, ct)) return false;
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Manager) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive && x.Role == BranchRole.BranchManager, ct);
    }

    public async Task<bool> CanManageInventoryAsync(ClaimsPrincipal user, Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await CanAccessBranchAsync(user, businessId, branchId, ct)) return false;
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Manager) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive &&
                 (x.Role == BranchRole.BranchManager || x.Role == BranchRole.WarehouseManager), ct);
    }

    public async Task<bool> CanSellAsync(ClaimsPrincipal user, Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await CanAccessBranchAsync(user, businessId, branchId, ct)) return false;
        if (!await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId && x.Type == BranchType.Retail, ct)) return false;
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Manager) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive &&
                 (x.Role == BranchRole.BranchManager || x.Role == BranchRole.Cashier || x.Role == BranchRole.SalesOperator), ct);
    }

    public async Task<bool> CanViewSalesAsync(ClaimsPrincipal user, Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await CanViewBranchHistoryAsync(user, businessId, branchId, ct)) return false;
        if (!await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId && x.Type == BranchType.Retail, ct)) return false;
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Manager) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(
            x => x.BranchId == branchId && x.UserId == userId && x.IsActive &&
                 (x.Role == BranchRole.BranchManager || x.Role == BranchRole.Cashier || x.Role == BranchRole.SalesOperator), ct);
    }

    public async Task<bool> CanViewFinanceAsync(ClaimsPrincipal user, Guid businessId, Guid? branchId, CancellationToken ct)
    {
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is null) return false;
        if (branchId is null) return role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Accountant or BusinessRole.Manager;
        if (!await CanViewBranchHistoryAsync(user, businessId, branchId.Value, ct)) return false;
        if (role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Accountant or BusinessRole.Manager) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(x => x.BranchId == branchId.Value && x.UserId == userId && x.IsActive &&
            (x.Role == BranchRole.BranchManager || x.Role == BranchRole.WarehouseManager), ct);
    }

    public async Task<bool> CanManageExpensesAsync(ClaimsPrincipal user, Guid businessId, Guid? branchId, CancellationToken ct)
    {
        var role = await GetBusinessRoleAsync(user, businessId, ct);
        if (role is null) return false;
        if (branchId is null) return role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Accountant or BusinessRole.Manager;
        if (!await CanViewBranchHistoryAsync(user, businessId, branchId.Value, ct)) return false;
        if (role is BusinessRole.Owner or BusinessRole.Admin or BusinessRole.Accountant or BusinessRole.Manager) return true;
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return await db.BranchMembers.AnyAsync(x => x.BranchId == branchId.Value && x.UserId == userId && x.IsActive &&
            x.Role == BranchRole.BranchManager, ct);
    }
}
