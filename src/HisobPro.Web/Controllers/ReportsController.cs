using HisobPro.Domain.Emuns;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/reports")]
public sealed class ReportsController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> Overview(Guid businessId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-29);
        if (start > end || end > DateOnly.FromDateTime(DateTime.UtcNow) || start < end.AddDays(-365))
            return BadRequest(new { error = "Выберите период до 366 дней, без будущих дат." });
        if (!await access.CanViewFinanceAsync(User, businessId, branchId, ct)) return Forbid();

        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.Name, x.CurrencyCode }).SingleOrDefaultAsync(ct);
        if (business is null) return NotFound();
        var branchQuery = db.Branches.AsNoTracking().Where(x => x.BusinessId == businessId && x.IsActive);
        var role = await access.GetBusinessRoleAsync(User, businessId, ct);
        if (role == BusinessRole.Employee)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
            branchQuery = branchQuery.Where(x => x.Members.Any(m => m.UserId == userId && m.IsActive));
        }
        var allowedBranchIds = await branchQuery.Select(x => x.Id).ToListAsync(ct);
        if (branchId.HasValue && !allowedBranchIds.Contains(branchId.Value)) return Forbid();

        var fromUtc = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var toUtc = new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var salesQuery = db.Sales.AsNoTracking().Where(x => x.BusinessId == businessId && x.CreatedAt >= fromUtc && x.CreatedAt < toUtc);
        var expensesQuery = db.Expenses.AsNoTracking().Where(x => x.BusinessId == businessId && !x.IsVoided && x.ExpenseDate >= start && x.ExpenseDate <= end);
        var movementQuery = db.StockMovements.AsNoTracking().Where(x => x.BusinessId == businessId && x.Type == StockMovementType.Receipt && x.CreatedAt >= fromUtc && x.CreatedAt < toUtc);
        var inventoryQuery = db.BranchInventories.AsNoTracking().Where(x => allowedBranchIds.Contains(x.BranchId) && x.Product!.IsActive);
        if (branchId.HasValue)
        {
            salesQuery = salesQuery.Where(x => x.BranchId == branchId.Value);
            expensesQuery = expensesQuery.Where(x => x.BranchId == branchId.Value);
            movementQuery = movementQuery.Where(x => x.BranchId == branchId.Value);
            inventoryQuery = inventoryQuery.Where(x => x.BranchId == branchId.Value);
        }

        var sales = await salesQuery.Select(x => new { x.CreatedAt, x.Total }).ToListAsync(ct);
        var purchases = await movementQuery.Join(db.Products.AsNoTracking(), m => m.ProductId, p => p.Id,
            (m, p) => new { m.CreatedAt, Amount = m.Quantity * p.PurchasePrice }).ToListAsync(ct);
        var expenseTotal = await expensesQuery.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var inventoryRows = await inventoryQuery.Select(x => new
        {
            x.ProductId,
            Name = x.Product!.Name,
            x.Product.SKU,
            x.Quantity,
            UnitCost = x.Product.PurchasePrice
        }).ToListAsync(ct);
        var stock = inventoryRows.GroupBy(x => new { x.ProductId, x.Name, x.SKU, x.UnitCost })
            .Select(group => new ReportStockRow(group.Key.ProductId, group.Key.Name, group.Key.SKU,
                group.Sum(x => x.Quantity), group.Key.UnitCost))
            .OrderBy(x => x.Quantity).Take(200).ToList();
        var salesByDay = sales.GroupBy(x => DateOnly.FromDateTime(x.CreatedAt.UtcDateTime)).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        var purchasesByDay = purchases.GroupBy(x => DateOnly.FromDateTime(x.CreatedAt.UtcDateTime)).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        var days = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(i => start.AddDays(i))
            .Select(day => new ReportDay(day, salesByDay.GetValueOrDefault(day), purchasesByDay.GetValueOrDefault(day))).ToArray();

        return Ok(new ReportsOverview(business.Name, business.CurrencyCode, start, end, sales.Sum(x => x.Total),
            purchases.Sum(x => x.Amount), expenseTotal, sales.Count, stock.Sum(x => x.Quantity),
            stock.Sum(x => x.Quantity * x.UnitCost), days, stock,
            "Закупки и стоимость остатков рассчитаны по текущей закупочной цене товара."));
    }
}

public sealed record ReportDay(DateOnly Date, decimal Sales, decimal Purchases);
public sealed record ReportStockRow(Guid ProductId, string Name, string SKU, decimal Quantity, decimal UnitCost);
public sealed record ReportsOverview(string BusinessName, string CurrencyCode, DateOnly From, DateOnly To,
    decimal Sales, decimal Purchases, decimal Expenses, int SaleCount, decimal StockQuantity, decimal StockValue,
    IReadOnlyList<ReportDay> Days, IReadOnlyList<ReportStockRow> Stock, string ValuationNote);
