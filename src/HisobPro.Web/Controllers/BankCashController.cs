using System.Data;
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
[Route("api/businesses/{businessId:guid}/cashflow")]
public sealed class BankCashController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] Guid? branchId, CancellationToken ct)
    {
        if (!await access.CanViewFinanceAsync(User, businessId, branchId, ct)) return Forbid();
        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.CreatedAt, x.CurrencyCode, x.InitialCashBalance, x.InitialBankBalance })
            .SingleOrDefaultAsync(ct);
        if (business is null) return NotFound();
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddDays(-29);
        if (start > end || start < end.AddYears(-10) || end > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { error = "Проверьте выбранный период." });
        var fromUtc = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var untilUtc = new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var query = db.Payments.AsNoTracking().Where(x => x.CreatedAt >= fromUtc && x.CreatedAt < untilUtc &&
            ((x.SaleId != null && x.Sale!.BusinessId == businessId) ||
             (x.PurchaseId != null && x.Purchase!.BusinessId == businessId)));
        if (branchId.HasValue) query = query.Where(x => x.SaleId != null ? x.Sale!.BranchId == branchId : x.Purchase!.BranchId == branchId);
        var rows = await query.OrderByDescending(x => x.CreatedAt).Take(500)
            .Select(x => new CashflowEntry(x.Id, x.CreatedAt, x.SaleId != null ? "Incoming" : "Outgoing",
                x.Method, x.Amount, x.CurrencyCode,
                x.SaleId != null ? "Продажа" : "Закупка",
                x.SaleId != null ? x.Sale!.ReceiptNumber : (x.Purchase!.InvoiceNumber ?? x.Purchase.SupplierName ?? "Закупка")))
            .ToListAsync(ct);
        var expensesQuery = db.Expenses.AsNoTracking().Where(x => x.BusinessId == businessId && !x.IsVoided &&
            x.ExpenseDate >= start && x.ExpenseDate <= end);
        if (branchId.HasValue) expensesQuery = expensesQuery.Where(x => x.BranchId == branchId.Value);
        var expenseRows = await expensesQuery.Select(x => new CashflowEntry(x.Id, x.CreatedAt, "Outgoing",
            x.PaymentMethod, x.Amount, x.CurrencyCode, $"Расход · {x.Category}", x.Description)).ToListAsync(ct);
        rows.AddRange(expenseRows);

        var mainBranchId = await db.Branches.AsNoTracking()
            .Where(x => x.BusinessId == businessId && x.IsActive && x.Type == BranchType.Retail)
            .OrderBy(x => x.CreatedAt).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        var openingBalanceAppliesToBranch = !branchId.HasValue || branchId == mainBranchId;
        if (openingBalanceAppliesToBranch && business.CreatedAt >= fromUtc && business.CreatedAt < untilUtc)
        {
            if (business.InitialCashBalance > 0)
                rows.Add(new CashflowEntry(businessId, business.CreatedAt, "Opening", "Cash",
                    business.InitialCashBalance, business.CurrencyCode, "Начальный остаток", "Касса"));
            if (business.InitialBankBalance > 0)
                rows.Add(new CashflowEntry(businessId, business.CreatedAt, "Opening", "Bank",
                    business.InitialBankBalance, business.CurrencyCode, "Начальный остаток", "Банк"));
        }
        rows = rows.OrderByDescending(x => x.Date).ToList();

        // Current balances use the complete transaction history, independent of the selected period.
        var allPayments = db.Payments.AsNoTracking().Where(x =>
            (x.SaleId != null && x.Sale!.BusinessId == businessId) ||
            (x.PurchaseId != null && x.Purchase!.BusinessId == businessId));
        if (branchId.HasValue)
            allPayments = allPayments.Where(x => x.SaleId != null ? x.Sale!.BranchId == branchId : x.Purchase!.BranchId == branchId);
        var cashIn = await allPayments.Where(x => x.Method == "Cash" && x.SaleId != null).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var cashOut = await allPayments.Where(x => x.Method == "Cash" && x.PurchaseId != null).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var bankIn = await allPayments.Where(x => x.Method != "Cash" && x.SaleId != null).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var bankOut = await allPayments.Where(x => x.Method != "Cash" && x.PurchaseId != null).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var allExpenses = db.Expenses.AsNoTracking().Where(x => x.BusinessId == businessId && !x.IsVoided && x.ExpenseDate <= DateOnly.FromDateTime(DateTime.UtcNow));
        if (branchId.HasValue) allExpenses = allExpenses.Where(x => x.BranchId == branchId.Value);
        var cashExpenses = await allExpenses.Where(x => x.PaymentMethod == "Cash").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var bankExpenses = await allExpenses.Where(x => x.PaymentMethod != "Cash").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var cashBalance = (openingBalanceAppliesToBranch ? business.InitialCashBalance : 0m) + cashIn - cashOut - cashExpenses;
        var bankBalance = (openingBalanceAppliesToBranch ? business.InitialBankBalance : 0m) + bankIn - bankOut - bankExpenses;
        var unpaidQuery = db.Purchases.AsNoTracking().Where(x => x.BusinessId == businessId &&
            x.Total > (x.Payments.Sum(p => (decimal?)p.Amount) ?? 0m));
        if (branchId.HasValue) unpaidQuery = unpaidQuery.Where(x => x.BranchId == branchId.Value);
        var unpaid = await unpaidQuery.OrderBy(x => x.CreatedAt).Take(200)
            .Select(x => new UnpaidPurchase(x.Id, x.BranchId, x.CreatedAt, x.SupplierName, x.InvoiceNumber, x.CurrencyCode,
                x.Total, x.Payments.Sum(p => (decimal?)p.Amount) ?? 0m)).ToListAsync(ct);
        var unpaidSalesQuery = db.Sales.AsNoTracking().Where(x => x.BusinessId == businessId &&
            x.Total > (x.Payments.Sum(p => (decimal?)p.Amount) ?? 0m));
        if (branchId.HasValue) unpaidSalesQuery = unpaidSalesQuery.Where(x => x.BranchId == branchId.Value);
        var unpaidSales = await unpaidSalesQuery.OrderBy(x => x.CreatedAt).Take(200)
            .Select(x => new UnpaidSale(x.Id, x.BranchId, x.CreatedAt, x.ReceiptNumber, x.CurrencyCode,
                x.Total, x.Payments.Sum(p => (decimal?)p.Amount) ?? 0m)).ToListAsync(ct);
        return Ok(new CashflowSummary(rows.Where(x => x.Direction == "Incoming").Sum(x => x.Amount),
            rows.Where(x => x.Direction == "Outgoing").Sum(x => x.Amount), rows, unpaid, unpaidSales,
            cashBalance, bankBalance, cashBalance + bankBalance));
    }

    [HttpPost("purchases/{purchaseId:guid}/payments")]
    public async Task<IActionResult> PayPurchase(Guid businessId, Guid purchaseId, CreatePurchasePaymentRequest request, CancellationToken ct)
    {
        var purchase = await db.Purchases.SingleOrDefaultAsync(x => x.Id == purchaseId && x.BusinessId == businessId, ct);
        if (purchase is null) return NotFound();
        if (!await access.CanManageExpensesAsync(User, businessId, purchase.BranchId, ct)) return Forbid();
        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount || request.Method is not ("Cash" or "Card" or "Transfer"))
            return BadRequest(new { error = "Укажите сумму больше нуля и способ оплаты." });
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var paid = await db.Payments.Where(x => x.PurchaseId == purchaseId).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var remaining = purchase.Total - paid;
        if (request.Amount > remaining) return Conflict(new { error = "Сумма превышает остаток к оплате.", remaining });
        db.Payments.Add(new Payment { PurchaseId = purchaseId, Method = request.Method, Amount = request.Amount, CurrencyCode = purchase.CurrencyCode });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(new { paid = paid + request.Amount, remaining = remaining - request.Amount });
    }

    [HttpPost("sales/{saleId:guid}/payments")]
    public async Task<IActionResult> ReceiveSalePayment(Guid businessId, Guid saleId, CreatePurchasePaymentRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var sale = await db.Sales.SingleOrDefaultAsync(x => x.Id == saleId && x.BusinessId == businessId, ct);
        if (sale is null) return NotFound();
        if (!await access.CanManageExpensesAsync(User, businessId, sale.BranchId, ct)) return Forbid();
        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount || request.Method is not ("Cash" or "Card" or "Transfer"))
            return BadRequest(new { error = "Укажите сумму больше нуля и способ оплаты." });
        var paid = await db.Payments.Where(x => x.SaleId == saleId).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var remaining = sale.Total - paid;
        if (request.Amount > remaining) return Conflict(new { error = "Сумма превышает остаток к получению.", remaining });
        db.Payments.Add(new Payment { SaleId = saleId, Method = request.Method, Amount = request.Amount, CurrencyCode = sale.CurrencyCode });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(new { paid = paid + request.Amount, remaining = remaining - request.Amount });
    }
}

public sealed record CreatePurchasePaymentRequest(decimal Amount, string Method);
public sealed record CashflowEntry(Guid Id, DateTimeOffset Date, string Direction, string Method, decimal Amount,
    string CurrencyCode, string SourceType, string SourceReference);
public sealed record UnpaidPurchase(Guid Id, Guid BranchId, DateTimeOffset Date, string? SupplierName,
    string? InvoiceNumber, string CurrencyCode, decimal Total, decimal Paid);
public sealed record UnpaidSale(Guid Id, Guid BranchId, DateTimeOffset Date, string ReceiptNumber,
    string CurrencyCode, decimal Total, decimal Paid);
public sealed record CashflowSummary(decimal Incoming, decimal Outgoing, IReadOnlyList<CashflowEntry> Entries,
    IReadOnlyList<UnpaidPurchase> UnpaidPurchases, IReadOnlyList<UnpaidSale> UnpaidSales,
    decimal CashBalance, decimal BankBalance, decimal TotalBalance);
