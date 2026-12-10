using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/categories")]
public sealed class ProductCategoriesController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid businessId, CancellationToken ct)
    {
        if (await access.GetBusinessRoleAsync(User, businessId, ct) is null) return Forbid();
        return Ok(await db.ProductCategories.AsNoTracking().Where(x => x.BusinessId == businessId)
            .OrderBy(x => x.Name).Select(x => new CategoryResponse(x.Id, x.Name)).ToListAsync(ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid businessId, CreateCategoryRequest request, CancellationToken ct)
    {
        if (!await access.CanManageCatalogAsync(User, businessId, ct)) return Forbid();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return BadRequest(new { error = "Введите название категории длиной до 100 символов." });
        if (!await db.Businesses.AnyAsync(x => x.Id == businessId && x.IsActive, ct)) return NotFound();
        var category = new ProductCategory { BusinessId = businessId, Name = name };
        db.ProductCategories.Add(category);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Conflict(new { error = "Такая категория уже есть." }); }
        return Ok(new CategoryResponse(category.Id, category.Name));
    }
}

public sealed record CreateCategoryRequest(string Name);
public sealed record CategoryResponse(Guid Id, string Name);
