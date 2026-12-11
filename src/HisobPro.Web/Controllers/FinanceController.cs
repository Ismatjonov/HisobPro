using System.Security.Claims;
using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/finance")]
public sealed class FinanceController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(Guid businessId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var range = ValidateRange(from, to);
        if (range.Error is not null) return BadRequest(new { error = range.Error });
        if (!await access.CanViewFinanceAsync(User, businessId, branchId, ct)) return Forbid();

        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.CurrencyCode }).SingleOrDefaultAsync(ct);
        if (business is null) return NotFound();

        var start = new DateTimeOffset(range.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var endExclusive = new DateTimeOffset(range.To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var sales = db.Sales.AsNoTracking().Where(x => x.BusinessId == businessId && x.CreatedAt >= start && x.CreatedAt < endExclusive);
        var expenses = db.Expenses.AsNoTracking().Where(x => x.BusinessId == businessId && !x.IsVoided &&
            x.ExpenseDate >= range.From && x.ExpenseDate <= range.To);
        if (branchId.HasValue)
        {
            sales = sales.Where(x => x.BranchId == branchId.Value);
            expenses = expenses.Where(x => x.BranchId == branchId.Value);
        }

        var salesRows = await sales.Select(x => new { x.CreatedAt, x.Total }).ToListAsync(ct);
        var expenseRows = await expenses.Select(x => new { x.ExpenseDate, x.Category, x.Amount }).ToListAsync(ct);
        var revenue = salesRows.Sum(x => x.Total);
        var expenseTotal = expenseRows.Sum(x => x.Amount);
        var count = salesRows.Count;
        var salesByDay = salesRows.GroupBy(x => DateOnly.FromDateTime(x.CreatedAt.UtcDateTime)).ToDictionary(g => g.Key, g => g.Sum(x => x.Total));
        var expensesByDay = expenseRows.GroupBy(x => x.ExpenseDate).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        var daily = Enumerable.Range(0, range.To.DayNumber - range.From.DayNumber + 1)
            .Select(i => range.From.AddDays(i))
            .Select(day => new FinanceDailyAmount(day, salesByDay.GetValueOrDefault(day), expensesByDay.GetValueOrDefault(day))).ToArray();
        var byCategory = expenseRows.GroupBy(x => x.Category)
            .Select(g => new FinanceCategoryAmount(g.Key, g.Sum(x => x.Amount)))
            .OrderByDescending(x => x.Amount).Take(8).ToArray();
        return Ok(new FinanceSummaryResponse(range.From, range.To, branchId, business.CurrencyCode, revenue, expenseTotal,
            revenue - expenseTotal, count, count == 0 ? 0m : decimal.Round(revenue / count, 2),
            revenue <= 0 ? null : decimal.Round(expenseTotal / revenue * 100, 1),
            "Результат рассчитан как выручка минус учтённые расходы; себестоимость и налоги не вычитаются.",
            daily, byCategory));
    }

    [HttpGet("expenses")]
    public async Task<IActionResult> ListExpenses(Guid businessId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Guid? branchId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var range = ValidateRange(from, to);
        if (range.Error is not null) return BadRequest(new { error = range.Error });
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new { error = "Page must be positive and pageSize must be between 1 and 100." });
        if (!await access.CanViewFinanceAsync(User, businessId, branchId, ct)) return Forbid();

        var query = db.Expenses.AsNoTracking().Where(x => x.BusinessId == businessId &&
            x.ExpenseDate >= range.From && x.ExpenseDate <= range.To);
        if (branchId.HasValue) query = query.Where(x => x.BranchId == branchId.Value);
        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.ExpenseDate).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ExpenseResponse(x.Id, x.BranchId, x.Category, x.Description, x.Amount, x.CurrencyCode,
                x.PaymentMethod, x.ExpenseDate, x.IsVoided, x.CreatedAt, x.CreatedBy, x.VoidedAt, x.VoidedBy))
            .ToListAsync(ct);
        return Ok(new ExpensePage(items, page, pageSize, totalCount));
    }

    [HttpPost("expenses")]
    public async Task<IActionResult> CreateExpense(Guid businessId, CreateExpenseRequest request, CancellationToken ct)
    {
        if (!await access.CanManageExpensesAsync(User, businessId, request.BranchId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Category) || request.Category.Trim().Length > 80 ||
            string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 500 ||
            request.Amount <= 0 || decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero) != request.Amount ||
            request.PaymentMethod is not ("Cash" or "Card" or "Transfer"))
            return BadRequest(new { error = "Category and description are required; amount must be positive with at most two decimal places." });
        if (request.ExpenseDate > DateOnly.FromDateTime(DateTime.UtcNow) || request.ExpenseDate < DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)))
            return BadRequest(new { error = "Expense date must be within the last ten years and not in the future." });

        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.CurrencyCode }).SingleOrDefaultAsync(ct);
        if (business is null) return NotFound();
        if (request.BranchId.HasValue && !await db.Branches.AnyAsync(x => x.Id == request.BranchId && x.BusinessId == businessId && x.IsActive, ct))
            return NotFound(new { error = "Branch not found." });

        var expense = new Expense
        {
            BusinessId = businessId,
            BranchId = request.BranchId,
            Category = request.Category.Trim(),
            Description = request.Description.Trim(),
            Amount = request.Amount,
            CurrencyCode = business.CurrencyCode,
            PaymentMethod = request.PaymentMethod,
            ExpenseDate = request.ExpenseDate,
            CreatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        };
        db.Expenses.Add(expense);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(ListExpenses), new { businessId, from = expense.ExpenseDate, to = expense.ExpenseDate },
            ToResponse(expense));
    }

    [HttpPost("expenses/{expenseId:guid}/void")]
    public async Task<IActionResult> VoidExpense(Guid businessId, Guid expenseId, CancellationToken ct)
    {
        var expense = await db.Expenses.SingleOrDefaultAsync(x => x.Id == expenseId && x.BusinessId == businessId, ct);
        if (expense is null) return NotFound();
        if (!await access.CanManageExpensesAsync(User, businessId, expense.BranchId, ct)) return Forbid();
        if (expense.IsVoided) return Ok(ToResponse(expense));
        expense.IsVoided = true;
        expense.VoidedAt = DateTimeOffset.UtcNow;
        expense.VoidedBy = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await db.SaveChangesAsync(ct);
        return Ok(ToResponse(expense));
    }

    private static ExpenseResponse ToResponse(Expense x) => new(x.Id, x.BranchId, x.Category, x.Description,
        x.Amount, x.CurrencyCode, x.PaymentMethod, x.ExpenseDate, x.IsVoided, x.CreatedAt, x.CreatedBy, x.VoidedAt, x.VoidedBy);

    private static (DateOnly From, DateOnly To, string? Error) ValidateRange(DateOnly? from, DateOnly? to)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var end = to ?? today;
        if (end > today) return (from ?? end, end, "Date range cannot include future dates.");
        var start = from ?? end.AddDays(-29);
        return start > end || start < today.AddYears(-10)
            ? (start, end, "Date range must be ordered and within the last ten years.")
            : (start, end, null);
    }
}

public sealed record CreateExpenseRequest(Guid? BranchId, string Category, string Description, decimal Amount,
    DateOnly ExpenseDate, string PaymentMethod = "Cash");
public sealed record ExpenseResponse(Guid Id, Guid? BranchId, string Category, string Description, decimal Amount,
    string CurrencyCode, string PaymentMethod, DateOnly ExpenseDate, bool IsVoided, DateTimeOffset CreatedAt, string CreatedBy,
    DateTimeOffset? VoidedAt, string? VoidedBy);
public sealed record ExpensePage(IReadOnlyList<ExpenseResponse> Items, int Page, int PageSize, int TotalCount);
public sealed record FinanceSummaryResponse(DateOnly From, DateOnly To, Guid? BranchId, string CurrencyCode,
    decimal SalesRevenue, decimal RecordedExpenses, decimal OperatingResultBeforeCostOfGoodsAndTax,
    int CompletedSales, decimal AverageSaleAmount, decimal? ExpenseSharePercent, string CalculationNote,
    IReadOnlyList<FinanceDailyAmount> Daily, IReadOnlyList<FinanceCategoryAmount> ExpensesByCategory);
public sealed record FinanceDailyAmount(DateOnly Date, decimal Sales, decimal Expenses);
public sealed record FinanceCategoryAmount(string Name, decimal Amount);
