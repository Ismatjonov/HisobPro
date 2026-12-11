using HisobPro.Domain.Emuns;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/dashboard")]
public sealed class DashboardController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Summary(Guid businessId, CancellationToken ct)
    {
        if (!await access.CanViewFinanceAsync(User, businessId, null, ct)) return Forbid();
        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.CurrencyCode, x.Name }).SingleOrDefaultAsync(ct);
        if (business is null) return NotFound();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = today.AddDays(-29);
        var from = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var until = new DateTimeOffset(today.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var sales = await db.Sales.AsNoTracking().Where(x => x.BusinessId == businessId && x.CreatedAt >= from && x.CreatedAt < until)
            .Select(x => new { x.CreatedAt, x.Total }).ToListAsync(ct);
        var receipts = await db.StockMovements.AsNoTracking()
            .Where(x => x.BusinessId == businessId && x.Type == StockMovementType.Receipt && x.CreatedAt >= from && x.CreatedAt < until)
            .Join(db.Products.AsNoTracking(), m => m.ProductId, p => p.Id, (m, p) => new { m.CreatedAt, Amount = m.Quantity * p.PurchasePrice })
            .ToListAsync(ct);
        var salesByDay = sales.GroupBy(x => DateOnly.FromDateTime(x.CreatedAt.UtcDateTime)).ToDictionary(x => x.Key, x => x.Sum(y => y.Total));
        var purchasesByDay = receipts.GroupBy(x => DateOnly.FromDateTime(x.CreatedAt.UtcDateTime)).ToDictionary(x => x.Key, x => x.Sum(y => y.Amount));
        var days = Enumerable.Range(0, 30).Select(offset => start.AddDays(offset)).ToArray();
        var expenseRows = await db.Expenses.AsNoTracking().Where(x => x.BusinessId == businessId && !x.IsVoided && x.ExpenseDate >= start && x.ExpenseDate <= today)
            .Select(x => new { x.ExpenseDate, x.Category, x.Amount }).ToListAsync(ct);
        var expenses = expenseRows.Sum(x => x.Amount);
        var topProductRows = await db.SaleItems.AsNoTracking()
            .Join(db.Sales.AsNoTracking().Where(sale => sale.BusinessId == businessId && sale.CreatedAt >= from && sale.CreatedAt < until),
                item => item.SaleId, sale => sale.Id, (item, _) => item)
            .GroupBy(item => item.ProductName)
            .Select(group => new
            {
                Name = group.Key,
                Revenue = group.Sum(item => item.LineTotal),
                Quantity = group.Sum(item => item.Quantity)
            })
            .OrderByDescending(item => item.Revenue).Take(5).ToListAsync(ct);
        var topProducts = topProductRows.Select(x => new DashboardTopProduct(x.Name, x.Revenue, x.Quantity)).ToArray();
        var branchRevenueRows = await db.Sales.AsNoTracking().Where(x => x.BusinessId == businessId && x.CreatedAt >= from && x.CreatedAt < until)
            .Join(db.Branches.AsNoTracking(), sale => sale.BranchId, branch => branch.Id,
                (sale, branch) => new { branch.Name, sale.Total })
            .GroupBy(x => x.Name).Select(g => new { Name = g.Key, Revenue = g.Sum(x => x.Total) })
            .OrderByDescending(x => x.Revenue).Take(6).ToListAsync(ct);
        var revenueByBranch = branchRevenueRows.Select(x => new DashboardBranchRevenue(x.Name, x.Revenue)).ToArray();
        var stockRows = await db.BranchInventories.AsNoTracking()
            .Where(x => x.Branch!.BusinessId == businessId && x.Product!.IsActive)
            .Select(x => new { x.BranchId, x.ProductId, x.Quantity })
            .ToListAsync(ct);
        var activeProducts = await db.Products.AsNoTracking().Where(x => x.BusinessId == businessId && x.IsActive)
            .Select(x => new { x.Id, x.Name, x.MinimumStockLevel }).ToListAsync(ct);
        var activeBranches = await db.Branches.AsNoTracking().Where(x => x.BusinessId == businessId && x.IsActive)
            .Select(x => new { x.Id, x.Name }).ToDictionaryAsync(x => x.Id, ct);
        var productsById = activeProducts.ToDictionary(x => x.Id);
        var lowStock = stockRows.Where(stock => productsById.ContainsKey(stock.ProductId) && activeBranches.ContainsKey(stock.BranchId))
            .Where(stock => stock.Quantity <= productsById[stock.ProductId].MinimumStockLevel)
            .Select(stock => new DashboardLowStock(stock.ProductId, productsById[stock.ProductId].Name,
                activeBranches[stock.BranchId].Name, stock.Quantity, productsById[stock.ProductId].MinimumStockLevel))
            .OrderBy(x => x.Quantity).ToList();
        var salesCount = sales.Count;
        var activeEmployees = await db.BusinessMembers.CountAsync(x => x.BusinessId == businessId && x.IsActive && x.Role != BusinessRole.Owner, ct);
        var expenseByCategory = expenseRows.GroupBy(x => x.Category)
            .Select(g => new DashboardCategoryAmount(g.Key, g.Sum(x => x.Amount)))
            .OrderByDescending(x => x.Amount).Take(6).ToList();
        var expenseByDay = expenseRows.GroupBy(x => x.ExpenseDate).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        return Ok(new DashboardSummary(business.Name, business.CurrencyCode,
            sales.Sum(x => x.Total), receipts.Sum(x => x.Amount), expenses, salesCount,
            sales.Sum(x => x.Total) - expenses,
            await db.Products.CountAsync(x => x.BusinessId == businessId && x.IsActive, ct),
            await db.Branches.CountAsync(x => x.BusinessId == businessId && x.IsActive, ct),
            activeEmployees, lowStock.Count,
            days.Select(day => new DashboardDay(day, salesByDay.GetValueOrDefault(day), purchasesByDay.GetValueOrDefault(day), expenseByDay.GetValueOrDefault(day))).ToArray(),
            topProducts, expenseByCategory, revenueByBranch, lowStock,
            "Операционный результат не вычитает себестоимость и налоги. Закупки оценены по текущей закупочной цене товара."));
    }
}

public sealed record DashboardDay(DateOnly Date, decimal Sales, decimal Purchases, decimal Expenses);
public sealed record DashboardTopProduct(string Name, decimal Revenue, decimal Quantity);
public sealed record DashboardCategoryAmount(string Name, decimal Amount);
public sealed record DashboardBranchRevenue(string Name, decimal Revenue);
public sealed record DashboardLowStock(Guid ProductId, string Name, string BranchName, decimal Quantity, decimal MinimumStockLevel);
public sealed record DashboardSummary(string BusinessName, string CurrencyCode, decimal SalesTotal, decimal PurchasesTotal,
    decimal ExpensesTotal, int SalesCount, decimal OperatingResult, int ProductsCount, int BranchesCount, int EmployeesCount,
    int LowStockCount, IReadOnlyList<DashboardDay> Days, IReadOnlyList<DashboardTopProduct> TopProducts,
    IReadOnlyList<DashboardCategoryAmount> ExpensesByCategory, IReadOnlyList<DashboardBranchRevenue> RevenueByBranch,
    IReadOnlyList<DashboardLowStock> LowStockProducts, string PurchasesNote);
