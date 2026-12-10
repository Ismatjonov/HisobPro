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
[Route("api/businesses/{businessId:guid}/purchases")]
public sealed class PurchasesController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        var role = await access.GetBusinessRoleAsync(User, businessId, ct);
        if (role is null) return Forbid();
        var query = db.Purchases.AsNoTracking().Where(x => x.BusinessId == businessId);
        if (branchId.HasValue)
        {
            if (!await access.CanViewBranchHistoryAsync(User, businessId, branchId.Value, ct)) return Forbid();
            query = query.Where(x => x.BranchId == branchId.Value);
        }
        else if (role == BusinessRole.Employee)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            query = query.Where(x => db.BranchMembers.Any(m => m.BranchId == x.BranchId && m.UserId == userId && m.IsActive));
        }
        var headers = await query.OrderByDescending(x => x.CreatedAt).Take(300)
            .Select(x => new
            {
                x.Id,
                x.BranchId,
                x.CreatedAt,
                x.SupplierName,
                x.InvoiceNumber,
                x.CurrencyCode,
                x.Total,
                Paid = x.Payments.Sum(p => (decimal?)p.Amount) ?? 0m
            }).ToListAsync(ct);
        if (headers.Count == 0) return Ok(Array.Empty<PurchaseListItem>());

        var purchaseIds = headers.Select(x => x.Id).ToArray();
        var lineRows = await db.PurchaseItems.AsNoTracking().Where(x => purchaseIds.Contains(x.PurchaseId))
            .Select(x => new { x.PurchaseId, x.ProductId, x.ProductName, x.Quantity, x.UnitCost, x.LineTotal })
            .ToListAsync(ct);
        var linesByPurchase = lineRows.GroupBy(x => x.PurchaseId).ToDictionary(
            group => group.Key,
            group => (IReadOnlyList<PurchaseLineResponse>)group.Select(x =>
                new PurchaseLineResponse(x.ProductId, x.ProductName, x.Quantity, x.UnitCost, x.LineTotal)).ToArray());
        var items = headers.Select(x => new PurchaseListItem(x.Id, x.BranchId, x.CreatedAt, x.SupplierName,
            x.InvoiceNumber, x.CurrencyCode, x.Total, x.Paid, x.Total - x.Paid,
            linesByPurchase.GetValueOrDefault(x.Id) ?? Array.Empty<PurchaseLineResponse>())).ToArray();
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid businessId, CreatePurchaseRequest request, CancellationToken ct)
    {
        if (!await access.CanManageInventoryAsync(User, businessId, request.BranchId, ct)) return Forbid();
        if (request.Items is null || request.Items.Count is < 1 or > 100 ||
            request.Items.Select(x => x.ProductId).Distinct().Count() != request.Items.Count ||
            request.Items.Any(x => x.ProductId == Guid.Empty || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity ||
                                   x.UnitCost < 0 || decimal.Round(x.UnitCost, 2) != x.UnitCost))
            return BadRequest(new { error = "Добавьте от 1 до 100 уникальных товаров. Количество и цена должны быть корректны." });
        if (request.SupplierName?.Length > 160 || request.InvoiceNumber?.Length > 64)
            return BadRequest(new { error = "Проверьте длину названия поставщика и номера документа." });

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var business = await db.Businesses.AsNoTracking().Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.CurrencyCode }).SingleOrDefaultAsync(ct);
        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == request.BranchId && x.BusinessId == businessId && x.IsActive, ct);
        if (business is null || branch is null) return NotFound(new { error = "Бизнес или филиал не найден." });
        var productIds = request.Items.Select(x => x.ProductId).ToArray();
        var products = await db.Products.Where(x => x.BusinessId == businessId && x.IsActive && productIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);
        if (products.Count != request.Items.Count) return BadRequest(new { error = "Один или несколько товаров не найдены." });

        var inventories = await db.BranchInventories.Where(x => x.BranchId == branch.Id && productIds.Contains(x.ProductId))
            .ToDictionaryAsync(x => x.ProductId, ct);
        var purchase = new Purchase
        {
            BusinessId = businessId,
            BranchId = branch.Id,
            SupplierName = TrimOrNull(request.SupplierName),
            InvoiceNumber = TrimOrNull(request.InvoiceNumber),
            CurrencyCode = business.CurrencyCode,
            CreatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            Items = request.Items.Select(item =>
            {
                var product = products[item.ProductId];
                var lineTotal = decimal.Round(item.Quantity * item.UnitCost, 2, MidpointRounding.AwayFromZero);
                return new PurchaseItem { ProductId = product.Id, ProductName = product.Name, Quantity = item.Quantity, UnitCost = item.UnitCost, LineTotal = lineTotal };
            }).ToList()
        };
        purchase.Total = purchase.Items.Sum(x => x.LineTotal);
        db.Purchases.Add(purchase);
        foreach (var item in request.Items)
        {
            var product = products[item.ProductId];
            product.PurchasePrice = item.UnitCost;
            if (inventories.TryGetValue(item.ProductId, out var inventory)) inventory.Quantity += item.Quantity;
            else db.BranchInventories.Add(new BranchInventory { BranchId = branch.Id, ProductId = product.Id, Quantity = item.Quantity });
            db.StockMovements.Add(new StockMovement
            {
                BusinessId = businessId, BranchId = branch.Id, ProductId = product.Id, Type = StockMovementType.Receipt,
                Quantity = item.Quantity, Reference = purchase.InvoiceNumber ?? $"Закупка {purchase.Id.ToString()[..8]}",
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
            });
        }
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            return Conflict(new { error = "Не удалось сохранить закупку. Обновите склад и попробуйте снова." });
        }
        return Ok(new PurchaseListItem(purchase.Id, purchase.BranchId, purchase.CreatedAt, purchase.SupplierName,
            purchase.InvoiceNumber, purchase.CurrencyCode, purchase.Total, 0, purchase.Total,
            purchase.Items.Select(x => new PurchaseLineResponse(x.ProductId, x.ProductName, x.Quantity, x.UnitCost, x.LineTotal)).ToArray()));
    }

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record PurchaseItemRequest(Guid ProductId, decimal Quantity, decimal UnitCost);
public sealed record CreatePurchaseRequest(Guid BranchId, IReadOnlyList<PurchaseItemRequest> Items,
    string? SupplierName = null, string? InvoiceNumber = null);
public sealed record PurchaseLineResponse(Guid ProductId, string ProductName, decimal Quantity, decimal UnitCost, decimal LineTotal);
public sealed record PurchaseListItem(Guid Id, Guid BranchId, DateTimeOffset CreatedAt, string? SupplierName,
    string? InvoiceNumber, string CurrencyCode, decimal Total, decimal Paid, decimal Remaining,
    IReadOnlyList<PurchaseLineResponse> Items);
