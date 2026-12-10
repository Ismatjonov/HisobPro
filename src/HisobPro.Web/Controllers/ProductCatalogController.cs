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
[Route("api/businesses/{businessId:guid}/products")]
public sealed class ProductCatalogController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, [FromQuery] string? search, CancellationToken ct)
    {
        if (await access.GetBusinessRoleAsync(User, businessId, ct) is null) return Forbid();
        var query = db.Products.AsNoTracking().Where(x => x.BusinessId == businessId && x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.SKU == term || x.Barcode == term);
        }

        var products = (await query.OrderBy(x => x.Name).Take(200).ToListAsync(ct))
            .Select(ToResponse).ToList();
        return Ok(products);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid businessId, ProductRequest request, CancellationToken ct)
    {
        if (!await access.CanManageCatalogAsync(User, businessId, ct)) return Forbid();
        var error = Validate(request);
        if (error is not null) return BadRequest(new { error });
        if (request.InitialStockQuantity > 0 && request.InitialBranchId is null)
            return BadRequest(new { error = "Select a branch for the initial stock." });
        if (request.InitialStockQuantity > 0 &&
            !await access.CanManageInventoryAsync(User, businessId, request.InitialBranchId!.Value, ct)) return Forbid();
        if (!await db.Businesses.AnyAsync(x => x.Id == businessId && x.IsActive, ct)) return NotFound();

        var product = new Product { BusinessId = businessId };
        Apply(product, request);
        db.Products.Add(product);
        await using var transaction = request.InitialStockQuantity > 0
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        if (request.InitialStockQuantity > 0)
        {
            var branchId = request.InitialBranchId!.Value;
            if (!await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId && x.IsActive, ct))
                return NotFound(new { error = "Branch not found." });
            db.BranchInventories.Add(new BranchInventory
            {
                BranchId = branchId,
                ProductId = product.Id,
                Quantity = request.InitialStockQuantity
            });
            db.StockMovements.Add(new StockMovement
            {
                BusinessId = businessId,
                BranchId = branchId,
                ProductId = product.Id,
                Type = StockMovementType.OpeningBalance,
                Quantity = request.InitialStockQuantity,
                Reference = $"Initial stock · {product.SKU}",
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
            });
        }
        try
        {
            await db.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            return Conflict(new { error = "SKU or barcode is already used, or the initial stock could not be saved." });
        }

        return CreatedAtAction(nameof(List), new { businessId }, ToResponse(product));
    }

    [HttpPut("{productId:guid}")]
    public async Task<IActionResult> Update(Guid businessId, Guid productId, ProductRequest request, CancellationToken ct)
    {
        if (!await access.CanManageCatalogAsync(User, businessId, ct)) return Forbid();
        var error = Validate(request);
        if (error is not null) return BadRequest(new { error });
        if (request.InitialStockQuantity != 0 || request.InitialBranchId is not null)
            return BadRequest(new { error = "Initial stock can only be set when creating a product. Use inventory movements to change existing stock." });
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == productId && x.BusinessId == businessId && x.IsActive, ct);
        if (product is null) return NotFound();
        Apply(product, request);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { error = "SKU or barcode is already used in this business." }); }
        return Ok(ToResponse(product));
    }

    [HttpDelete("{productId:guid}")]
    public async Task<IActionResult> Archive(Guid businessId, Guid productId, CancellationToken ct)
    {
        if (!await access.CanManageCatalogAsync(User, businessId, ct)) return Forbid();
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == productId && x.BusinessId == businessId && x.IsActive, ct);
        if (product is null) return NotFound();
        product.IsActive = false;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string? Validate(ProductRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Trim().Length > 200) return "Product name is required and must be at most 200 characters.";
        if (string.IsNullOrWhiteSpace(r.SKU) || r.SKU.Trim().Length > 64) return "SKU is required and must be at most 64 characters.";
        if (r.Barcode?.Length > 64 || r.Category?.Length > 100) return "Barcode or category is too long.";
        if (r.PurchasePrice < 0 || r.SalePrice < 0 || r.MinimumStockLevel < 0 || r.InitialStockQuantity < 0 ||
            decimal.Round(r.InitialStockQuantity, 3) != r.InitialStockQuantity) return "Prices and stock must be non-negative; stock supports at most three decimal places.";
        if (r.Description?.Length > 2000) return "Description must be at most 2000 characters.";
        return null;
    }

    private static void Apply(Product product, ProductRequest r)
    {
        product.Name = r.Name.Trim();
        product.SKU = r.SKU.Trim();
        product.Barcode = string.IsNullOrWhiteSpace(r.Barcode) ? null : r.Barcode.Trim();
        product.Category = string.IsNullOrWhiteSpace(r.Category) ? null : r.Category.Trim();
        product.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        product.PurchasePrice = decimal.Round(r.PurchasePrice, 2);
        product.SalePrice = decimal.Round(r.SalePrice, 2);
        product.MinimumStockLevel = decimal.Round(r.MinimumStockLevel, 3);
    }

    private static ProductResponse ToResponse(Product x) =>
        new(x.Id, x.Name, x.SKU, x.Barcode, x.Category, x.Description, x.PurchasePrice, x.SalePrice, x.MinimumStockLevel);
}

public sealed record ProductRequest(string Name, string SKU, decimal PurchasePrice, decimal SalePrice,
    string? Barcode = null, string? Category = null, string? Description = null, decimal MinimumStockLevel = 0,
    Guid? InitialBranchId = null, decimal InitialStockQuantity = 0);
public sealed record ProductResponse(Guid Id, string Name, string SKU, string? Barcode, string? Category,
    string? Description, decimal PurchasePrice, decimal SalePrice, decimal MinimumStockLevel);
