using System.Security.Claims;
using HisobPro.Application.Sales;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/branches/{branchId:guid}/sales")]
public sealed class SalesController(ApplicationDbContext db, TenantAccessService access, ISaleService sales) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Complete(Guid businessId, Guid branchId, CompleteSaleRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken ct)
    {
        if (!await access.CanViewSalesAsync(User, businessId, branchId, ct)) return Forbid();
        if (request.Items is null || request.Items.Count is < 1 or > 100)
            return BadRequest(new { error = "A sale must have between 1 and 100 items." });
        if (request.Discount < 0 || request.PaymentAmount < 0)
            return BadRequest(new { error = "Discount and payment amount cannot be negative." });

        var command = new CompleteSaleCommand(request.Discount, request.PaymentMethod,
            request.PaymentAmount, request.Items.Select(x => new SaleLineCommand(x.ProductId, x.Quantity)).ToArray());
        var result = await sales.CompleteAsync(businessId, branchId, idempotencyKey ?? string.Empty,
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, command, ct);
        if (!result.Succeeded)
            return result.Conflict ? Conflict(new { error = result.Error }) : BadRequest(new { error = result.Error });

        return result.Replayed
            ? Ok(new SaleCompletedResponse(result.SaleId!.Value, result.ReceiptNumber!, result.Total!.Value, true))
            : CreatedAtAction(nameof(Details), new { businessId, branchId, saleId = result.SaleId },
                new SaleCompletedResponse(result.SaleId!.Value, result.ReceiptNumber!, result.Total!.Value, false));
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, Guid branchId, [FromQuery] DateTimeOffset? since,
        [FromQuery] DateTimeOffset? until, CancellationToken ct)
    {
        if (!await access.CanViewSalesAsync(User, businessId, branchId, ct)) return Forbid();
        var query = db.Sales.AsNoTracking().Where(x => x.BusinessId == businessId && x.BranchId == branchId);
        if (since.HasValue) query = query.Where(x => x.CreatedAt >= since.Value);
        if (until.HasValue) query = query.Where(x => x.CreatedAt < until.Value);
        return Ok(await query.OrderByDescending(x => x.CreatedAt).Take(200)
            .Select(x => new SaleSummary(x.Id, x.ReceiptNumber, x.CreatedAt, x.Total, x.CurrencyCode, x.CreatedBy))
            .ToListAsync(ct));
    }

    [HttpGet("{saleId:guid}")]
    public async Task<IActionResult> Details(Guid businessId, Guid branchId, Guid saleId, CancellationToken ct)
    {
        if (!await access.CanSellAsync(User, businessId, branchId, ct)) return Forbid();
        var sale = await db.Sales.AsNoTracking()
            .Where(x => x.Id == saleId && x.BusinessId == businessId && x.BranchId == branchId)
            .Select(x => new SaleDetailsResponse(x.Id, x.ReceiptNumber, x.CreatedAt, x.CurrencyCode,
                x.Subtotal, x.Discount, x.Total,
                x.Items.Select(i => new SaleItemResponse(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.LineTotal)).ToList(),
                x.Payments.Select(p => new PaymentResponse(p.Method, p.Amount, p.CurrencyCode)).ToList()))
            .SingleOrDefaultAsync(ct);
        return sale is null ? NotFound() : Ok(sale);
    }
}

public sealed record CompleteSaleRequest(decimal Discount, string PaymentMethod, decimal PaymentAmount,
    IReadOnlyList<CompleteSaleItemRequest> Items);
public sealed record CompleteSaleItemRequest(Guid ProductId, decimal Quantity);
public sealed record SaleCompletedResponse(Guid Id, string ReceiptNumber, decimal Total, bool Replayed);
public sealed record SaleSummary(Guid Id, string ReceiptNumber, DateTimeOffset CreatedAt, decimal Total, string CurrencyCode, string CreatedBy);
public sealed record SaleDetailsResponse(Guid Id, string ReceiptNumber, DateTimeOffset CreatedAt, string CurrencyCode,
    decimal Subtotal, decimal Discount, decimal Total, IReadOnlyList<SaleItemResponse> Items, IReadOnlyList<PaymentResponse> Payments);
public sealed record SaleItemResponse(Guid ProductId, string ProductName, decimal Quantity, decimal UnitPrice, decimal LineTotal);
public sealed record PaymentResponse(string Method, decimal Amount, string CurrencyCode);
