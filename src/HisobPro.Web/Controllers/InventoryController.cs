using System.Security.Claims;
using HisobPro.Application.Inventory;
using HisobPro.Domain.Emuns;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/branches/{branchId:guid}/inventory")]
public sealed class InventoryController(ApplicationDbContext db, TenantAccessService access, IInventoryService inventory) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, Guid branchId, CancellationToken ct)
    {
        if (!await access.CanAccessBranchAsync(User, businessId, branchId, ct)) return Forbid();
        var stock = await db.BranchInventories.AsNoTracking()
            .Where(x => x.BranchId == branchId && x.Product!.BusinessId == businessId && x.Product.IsActive)
            .OrderBy(x => x.Product!.Name).Take(500)
            .Select(x => new InventoryRow(x.ProductId, x.Product!.Name, x.Product.SKU, x.Product.Barcode,
                x.Quantity, x.Product.MinimumStockLevel, x.Quantity <= x.Product.MinimumStockLevel))
            .ToListAsync(ct);
        return Ok(stock);
    }

    [HttpPost("receive")]
    public Task<IActionResult> Receive(Guid businessId, Guid branchId, StockChangeRequest request, CancellationToken ct) =>
        Change(businessId, branchId, request, StockMovementType.Receipt, ct);

    [HttpPost("adjust")]
    public Task<IActionResult> Adjust(Guid businessId, Guid branchId, StockChangeRequest request, CancellationToken ct) =>
        Change(businessId, branchId, request, StockMovementType.Adjustment, ct);

    [HttpGet("movements")]
    public async Task<IActionResult> Movements(Guid businessId, Guid branchId, [FromQuery] Guid? productId,
        [FromQuery] DateTimeOffset? since, CancellationToken ct)
    {
        if (!await access.CanViewBranchHistoryAsync(User, businessId, branchId, ct)) return Forbid();
        var query = db.StockMovements.AsNoTracking().Where(x => x.BusinessId == businessId && x.BranchId == branchId);
        if (productId.HasValue) query = query.Where(x => x.ProductId == productId.Value);
        if (since.HasValue) query = query.Where(x => x.CreatedAt >= since.Value);
        return Ok(await query.OrderByDescending(x => x.CreatedAt).Take(500)
            .Select(x => new StockMovementRow(x.Id, x.ProductId, x.Type, x.Quantity, x.Reference, x.UserId, x.CreatedAt))
            .ToListAsync(ct));
    }

    [HttpPost("transfers")]
    public async Task<IActionResult> Transfer(Guid businessId, Guid branchId, TransferStockRequest request, CancellationToken ct)
    {
        if (!await access.CanManageInventoryAsync(User, businessId, branchId, ct) ||
            !await access.CanManageInventoryAsync(User, businessId, request.ToBranchId, ct)) return Forbid();
        var result = await inventory.TransferAsync(businessId, branchId, request.ToBranchId,
            request.ProductId, request.Quantity, CurrentUserId(), ct);
        if (!result.Succeeded)
            return result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
                ? NotFound(new { error = result.Error }) : Conflict(new { error = result.Error });
        return Ok(new { fromBranchQuantity = result.FromQuantity, toBranchQuantity = result.ToQuantity });
    }

    private async Task<IActionResult> Change(Guid businessId, Guid branchId, StockChangeRequest request,
        StockMovementType type, CancellationToken ct)
    {
        if (!await access.CanManageInventoryAsync(User, businessId, branchId, ct)) return Forbid();
        if (request.Quantity <= 0 || decimal.Round(request.Quantity, 3) != request.Quantity)
            return BadRequest(new { error = "Quantity must be positive and have at most three decimal places." });
        if (string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Trim().Length > 160)
            return BadRequest(new { error = "A reference of at most 160 characters is required." });

        var delta = type == StockMovementType.Receipt ? request.Quantity : request.Delta;
        if (type == StockMovementType.Adjustment && (delta == 0 || decimal.Round(delta, 3) != delta))
            return BadRequest(new { error = "Adjustment delta must be non-zero and have at most three decimal places." });
        if (type == StockMovementType.Adjustment && request.Quantity != Math.Abs(delta))
            return BadRequest(new { error = "Quantity must equal the absolute adjustment delta." });

        var result = await inventory.ChangeAsync(businessId, branchId, request.ProductId,
            delta, type, CurrentUserId(), request.Reference, ct);
        if (!result.Succeeded)
            return result.Error?.Contains("not found", StringComparison.OrdinalIgnoreCase) == true
                ? NotFound(new { error = result.Error }) : Conflict(new { error = result.Error, currentQuantity = result.Quantity });
        return Ok(new { quantity = result.Quantity });
    }

    private string CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated identity has no user identifier.");
}

public sealed record StockChangeRequest(Guid ProductId, decimal Quantity, decimal Delta = 0, string? Reference = null);
public sealed record TransferStockRequest(Guid ToBranchId, Guid ProductId, decimal Quantity);
public sealed record InventoryRow(Guid ProductId, string Name, string SKU, string? Barcode, decimal Quantity,
    decimal MinimumStockLevel, bool IsLowStock);
public sealed record StockMovementRow(Guid Id, Guid ProductId, StockMovementType Type, decimal Quantity,
    string? Reference, string UserId, DateTimeOffset CreatedAt);
