using HisobPro.Infrastructure.Data;
using HisobPro.Web.Services;
using HisobPro.Domain.Emuns;
using HisobPro.Domain.Entities;
using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/businesses/{businessId:guid}/economic-analysis")]
public sealed class EconomicAnalysisController(ApplicationDbContext db, TenantAccessService access) : ControllerBase
{
    [HttpPost("demo-business")]
    public async Task<IActionResult> CreateDemoBusiness(Guid businessId, CancellationToken ct)
    {
        if (!await access.CanManageBusinessAsync(User, businessId, ct)) return Forbid();
        var source = await db.Businesses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == businessId && x.IsActive, ct);
        if (source is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        const string demoName = "[ДЕМО] HisobPro · учебный бизнес";

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var existing = await db.Businesses.AsNoTracking()
            .Where(x => x.OwnerId == userId && x.Name == demoName && x.IsActive)
            .Select(x => new { x.Id, x.Name, x.CurrencyCode })
            .SingleOrDefaultAsync(ct);
        if (existing is not null)
        {
            await transaction.CommitAsync(ct);
            return Ok(new DemoBusinessResponse(existing.Id, existing.Name, existing.CurrencyCode, true, 0, 0, 0));
        }

        var now = DateTimeOffset.UtcNow;
        var demo = new Business { Name = demoName, OwnerId = userId, CurrencyCode = source.CurrencyCode, CreatedAt = now };
        var retail = new Branch { BusinessId = demo.Id, Name = "Магазин (демо)", Type = BranchType.Retail, CreatedAt = now };
        var warehouse = new Branch { BusinessId = demo.Id, Name = "Склад (демо)", Type = BranchType.CentralWarehouse, CreatedAt = now };
        db.Businesses.Add(demo);
        db.BusinessMembers.Add(new BusinessMember { BusinessId = demo.Id, UserId = userId, Role = BusinessRole.Owner, CreatedAt = now });
        db.Branches.AddRange(retail, warehouse);
        db.BranchMembers.AddRange(
            new BranchMember { BranchId = retail.Id, UserId = userId, Role = BranchRole.BranchManager, CreatedAt = now },
            new BranchMember { BranchId = warehouse.Id, UserId = userId, Role = BranchRole.WarehouseManager, CreatedAt = now });

        var productSpecs = new[]
        {
            (Name: "Кабель USB-C (демо)", Sku: "DEMO-USB-C", Category: "Кабели", Cost: 18m, Price: 39m),
            (Name: "Мышь беспроводная (демо)", Sku: "DEMO-MOUSE", Category: "Периферия", Cost: 55m, Price: 110m),
            (Name: "Наушники Bluetooth (демо)", Sku: "DEMO-HEADSET", Category: "Аудио", Cost: 120m, Price: 235m),
            (Name: "Зарядное устройство (демо)", Sku: "DEMO-CHARGER", Category: "Аксессуары", Cost: 85m, Price: 175m)
        };
        var products = productSpecs.Select(spec => new Product
        {
            BusinessId = demo.Id, Name = spec.Name, SKU = spec.Sku, Category = spec.Category,
            PurchasePrice = spec.Cost, SalePrice = spec.Price, MinimumStockLevel = 10, CreatedAt = now
        }).ToArray();
        db.Products.AddRange(products);
        db.ProductCategories.AddRange(new[] { "Кабели", "Периферия", "Аудио", "Аксессуары" }
            .Select(name => new ProductCategory { BusinessId = demo.Id, Name = name, CreatedAt = now }));

        var initialDate = new DateTimeOffset(now.Year, now.Month, 1, 7, 0, 0, TimeSpan.Zero).AddMonths(-12);
        for (var i = 0; i < products.Length; i++)
        {
            db.BranchInventories.Add(new BranchInventory
            {
                BranchId = retail.Id, ProductId = products[i].Id, Quantity = 180, CreatedAt = initialDate
            });
            db.StockMovements.Add(new StockMovement
            {
                BusinessId = demo.Id, BranchId = retail.Id, ProductId = products[i].Id,
                Type = StockMovementType.OpeningBalance, Quantity = 180,
                Reference = "Начальный остаток · демо", UserId = userId, CreatedAt = initialDate
            });
        }

        var saleCount = 0;
        var purchaseCount = 0;
        var expenseCount = 0;
        var categories = new[] { "Аренда", "Доставка", "Реклама" };
        var methods = new[] { "Cash", "Card", "Transfer" };
        var firstMonth = new DateOnly(now.Year, now.Month, 1).AddMonths(-11);
        for (var month = 0; month < 12; month++)
        {
            var period = firstMonth.AddMonths(month);
            var purchaseDate = new DateTimeOffset(period.Year, period.Month, 4, 9, 0, 0, TimeSpan.Zero);
            var purchase = new Purchase
            {
                BusinessId = demo.Id, BranchId = retail.Id, InvoiceNumber = $"DEMO-PO-{period:yyMM}",
                SupplierName = "Демо-поставщик", CurrencyCode = demo.CurrencyCode, CreatedBy = userId, CreatedAt = purchaseDate
            };
            for (var i = 0; i < products.Length; i++)
            {
                var spec = productSpecs[i];
                var cost = decimal.Round(spec.Cost * (1m + month * .006m), 2);
                var quantity = 32 + (month + i * 2) % 7 * 3;
                var lineTotal = decimal.Round(cost * quantity, 2);
                purchase.Items.Add(new PurchaseItem
                {
                    PurchaseId = purchase.Id, ProductId = products[i].Id, ProductName = products[i].Name,
                    Quantity = quantity, UnitCost = cost, LineTotal = lineTotal, CreatedAt = purchaseDate
                });
                products[i].PurchasePrice = cost;
                db.StockMovements.Add(new StockMovement
                {
                    BusinessId = demo.Id, BranchId = retail.Id, ProductId = products[i].Id,
                    Type = StockMovementType.Receipt, Quantity = quantity, Reference = purchase.InvoiceNumber,
                    UserId = userId, CreatedAt = purchaseDate
                });
            }
            purchase.Total = purchase.Items.Sum(x => x.LineTotal);
            db.Purchases.Add(purchase);
            db.Payments.Add(new Payment
            {
                PurchaseId = purchase.Id, Method = methods[month % methods.Length],
                Amount = decimal.Round(purchase.Total * .82m, 2), CurrencyCode = demo.CurrencyCode, CreatedAt = purchaseDate
            });
            purchaseCount++;

            for (var i = 0; i < products.Length; i++)
            {
                var saleDate = new DateTimeOffset(period.Year, period.Month, 7, 12, i * 2, 0, TimeSpan.Zero);
                var priceShift = ((month * 2 + i * 3) % 11) - 5;
                var price = decimal.Round(productSpecs[i].Price * (1m + priceShift * .025m), 2);
                var quantity = 34 - priceShift * 2 + ((month + i) % 4) - 1;
                var lineTotal = decimal.Round(price * quantity, 2);
                var key = Guid.NewGuid().ToString("N");
                var sale = new Sale
                {
                    BusinessId = demo.Id, BranchId = retail.Id, ReceiptNumber = $"DEM-{period:yyMM}-{i + 1:D2}",
                    IdempotencyKey = key, IdempotencyFingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant(),
                    CurrencyCode = demo.CurrencyCode, Subtotal = lineTotal, Total = lineTotal,
                    CreatedBy = userId, CreatedAt = saleDate
                };
                sale.Items.Add(new SaleItem
                {
                    SaleId = sale.Id, ProductId = products[i].Id, ProductName = products[i].Name,
                    Quantity = quantity, UnitPrice = price, LineTotal = lineTotal, CreatedAt = saleDate
                });
                db.Sales.Add(sale);
                db.Payments.Add(new Payment
                {
                    SaleId = sale.Id, Method = methods[(month + i) % methods.Length], Amount = lineTotal,
                    CurrencyCode = demo.CurrencyCode, CreatedAt = saleDate
                });
                db.StockMovements.Add(new StockMovement
                {
                    BusinessId = demo.Id, BranchId = retail.Id, ProductId = products[i].Id,
                    Type = StockMovementType.Sale, Quantity = quantity,
                    Reference = sale.ReceiptNumber, UserId = userId, CreatedAt = saleDate
                });
                saleCount++;
            }

            var expenseDate = period.AddDays(9);
            var expenseAt = new DateTimeOffset(expenseDate.Year, expenseDate.Month, expenseDate.Day, 14, 0, 0, TimeSpan.Zero);
            db.Expenses.Add(new Expense
            {
                BusinessId = demo.Id, BranchId = retail.Id, Category = categories[month % categories.Length],
                Description = "Демонстрационный расход · учебные данные", Amount = 650m + month * 25m,
                CurrencyCode = demo.CurrencyCode, PaymentMethod = methods[month % methods.Length], ExpenseDate = expenseDate,
                CreatedBy = userId, CreatedAt = expenseAt
            });
            expenseCount++;
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(new DemoBusinessResponse(demo.Id, demo.Name, demo.CurrencyCode, false, saleCount, purchaseCount, expenseCount));
    }

    [HttpGet("history")]
    public async Task<IActionResult> History(Guid businessId, [FromQuery] string source,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] Guid? productId,
        CancellationToken ct)
    {
        if (!await access.CanViewFinanceAsync(User, businessId, null, ct)) return Forbid();

        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? end.AddMonths(-23);
        if (start > end || start < end.AddYears(-5) || end > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { error = "Выберите корректный период не длиннее пяти лет." });

        var business = await db.Businesses.AsNoTracking()
            .Where(x => x.Id == businessId && x.IsActive)
            .Select(x => new { x.Name, x.CurrencyCode })
            .SingleOrDefaultAsync(ct);
        if (business is null) return NotFound();

        var fromUtc = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var untilUtc = new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        var monthStart = new DateOnly(start.Year, start.Month, 1);
        var monthEnd = new DateOnly(end.Year, end.Month, 1);
        var months = Enumerable.Range(0, monthEnd.Month - monthStart.Month + 1 + (monthEnd.Year - monthStart.Year) * 12)
            .Select(i => monthStart.AddMonths(i)).ToArray();

        if (source == "price-demand")
        {
            if (productId is null) return BadRequest(new { error = "Выберите товар для анализа цены и спроса." });
            if (!await db.Products.AnyAsync(x => x.Id == productId && x.BusinessId == businessId, ct)) return NotFound();

            var grouped = await db.SaleItems.AsNoTracking()
                .Where(x => x.ProductId == productId && x.Sale!.BusinessId == businessId &&
                            x.Sale.CreatedAt >= fromUtc && x.Sale.CreatedAt < untilUtc)
                .GroupBy(x => new { x.Sale!.CreatedAt.Year, x.Sale.CreatedAt.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Quantity = group.Sum(item => item.Quantity),
                    Revenue = group.Sum(item => item.UnitPrice * item.Quantity)
                })
                .ToListAsync(ct);
            var byMonth = grouped.ToDictionary(x => new DateOnly(x.Year, x.Month, 1));
            var rows = months.Where(byMonth.ContainsKey).Select(month =>
            {
                var data = byMonth[month];
                return new EconomicHistoryPoint(month, data.Quantity == 0 ? 0 : data.Revenue / data.Quantity, data.Quantity);
            }).ToArray();
            var productName = await db.Products.AsNoTracking().Where(x => x.Id == productId).Select(x => x.Name).SingleAsync(ct);
            return Ok(new EconomicHistoryResult("price-demand", $"Цена и спрос · {productName}", "Средняя цена продажи",
                business.CurrencyCode, "Количество продаж", "шт.", rows,
                "Средняя цена взвешена по цене и количеству в строках продажи; общие скидки на чек не распределяются по товарам. Спрос — количество продаж за месяц, только за месяцы с продажами. Учитываются все филиалы бизнеса."));
        }

        if (source == "investment-profit")
        {
            var purchases = await db.PurchaseItems.AsNoTracking()
                .Where(x => x.Purchase!.BusinessId == businessId && x.Purchase.CreatedAt >= fromUtc && x.Purchase.CreatedAt < untilUtc)
                .GroupBy(x => new { x.Purchase!.CreatedAt.Year, x.Purchase.CreatedAt.Month })
                .Select(group => new { group.Key.Year, group.Key.Month, Amount = group.Sum(item => item.LineTotal) })
                .ToListAsync(ct);
            var sales = await db.SaleItems.AsNoTracking()
                .Join(db.Products.AsNoTracking(), item => item.ProductId, product => product.Id,
                    (item, product) => new { Item = item, product.PurchasePrice, product.BusinessId })
                .Where(x => x.BusinessId == businessId && x.Item.Sale!.BusinessId == businessId &&
                            x.Item.Sale.CreatedAt >= fromUtc && x.Item.Sale.CreatedAt < untilUtc)
                .GroupBy(x => new { x.Item.Sale!.CreatedAt.Year, x.Item.Sale.CreatedAt.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Revenue = group.Sum(row => row.Item.LineTotal),
                    EstimatedCost = group.Sum(row => row.Item.Quantity * row.PurchasePrice)
                })
                .ToListAsync(ct);
            var expenses = await db.Expenses.AsNoTracking()
                .Where(x => x.BusinessId == businessId && !x.IsVoided && x.ExpenseDate >= start && x.ExpenseDate <= end)
                .GroupBy(x => new { x.ExpenseDate.Year, x.ExpenseDate.Month })
                .Select(group => new { group.Key.Year, group.Key.Month, Amount = group.Sum(item => item.Amount) })
                .ToListAsync(ct);

            var purchaseByMonth = purchases.ToDictionary(x => new DateOnly(x.Year, x.Month, 1), x => x.Amount);
            var salesByMonth = sales.ToDictionary(x => new DateOnly(x.Year, x.Month, 1), x => x.Revenue - x.EstimatedCost);
            var expensesByMonth = expenses.ToDictionary(x => new DateOnly(x.Year, x.Month, 1), x => x.Amount);
            var rows = months.Select(month => new EconomicHistoryPoint(month,
                purchaseByMonth.GetValueOrDefault(month),
                salesByMonth.GetValueOrDefault(month) - expensesByMonth.GetValueOrDefault(month)))
                .Where(point => purchaseByMonth.ContainsKey(point.Period) || salesByMonth.ContainsKey(point.Period) || expensesByMonth.ContainsKey(point.Period))
                .ToArray();
            return Ok(new EconomicHistoryResult("investment-profit", "Закупки и операционная прибыль · оценка",
                "Закупки", business.CurrencyCode, "Операционная прибыль · оценка", business.CurrencyCode, rows,
                "Прибыль оценена как выручка по проданным товарам минус их текущая закупочная цена и записанные расходы. Историческая себестоимость по партиям не ведётся. Учитываются все филиалы бизнеса."));
        }

        return BadRequest(new { error = "Автоматическая загрузка доступна для исследований «Цена → спрос» и «Закупки → прибыль»." });
    }
}

public sealed record EconomicHistoryPoint(DateOnly Period, decimal X, decimal Y);
public sealed record EconomicHistoryResult(string Source, string Title, string XName, string XUnit,
    string YName, string YUnit, IReadOnlyList<EconomicHistoryPoint> Rows, string Note);
public sealed record DemoBusinessResponse(Guid BusinessId, string Name, string CurrencyCode,
    bool AlreadyExists, int Sales, int Purchases, int Expenses);
