using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using HisobPro.Application.Sales;
using HisobPro.Domain.Emuns;
using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Infrastructure.Services;

public sealed class SaleService(ApplicationDbContext db) : ISaleService
{
    public async Task<CompleteSaleResult> CompleteAsync(Guid businessId, Guid branchId, string idempotencyKey,
        string userId, CompleteSaleCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 100)
            return Failed("An idempotency key of at most 100 characters is required.");
        if (command.Items.Count is < 1 or > 100 || command.Items.Any(x => x.ProductId == Guid.Empty || x.Quantity <= 0 || decimal.Round(x.Quantity, 3) != x.Quantity))
            return Failed("A sale must have 1 to 100 valid product lines.");
        if (command.Items.Select(x => x.ProductId).Distinct().Count() != command.Items.Count)
            return Failed("A product can appear only once in a sale. Combine duplicate lines.");
        if (command.Discount < 0 || command.PaymentAmount < 0 ||
            command.PaymentMethod is not ("Cash" or "Card" or "Transfer"))
            return Failed("Invalid discount, payment amount, or payment method.");

        var fingerprint = MakeFingerprint(command);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var existing = await db.Sales.AsNoTracking()
            .SingleOrDefaultAsync(x => x.BusinessId == businessId && x.BranchId == branchId && x.IdempotencyKey == idempotencyKey, ct);
        if (existing is not null) return ReplayOrConflict(existing, fingerprint);

        var business = await db.Businesses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == businessId && x.IsActive, ct);
        var branchExists = await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId &&
            x.IsActive && x.Type == BranchType.Retail, ct);
        if (business is null || !branchExists) return Failed("Business or branch not found.");

        var productIds = command.Items.Select(x => x.ProductId).ToArray();
        var products = await db.Products.AsNoTracking()
            .Where(x => x.BusinessId == businessId && x.IsActive && productIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);
        if (products.Count != command.Items.Count) return Failed("One or more products were not found.");

        var quantities = await db.BranchInventories
            .Where(x => x.BranchId == branchId && productIds.Contains(x.ProductId))
            .ToDictionaryAsync(x => x.ProductId, ct);
        foreach (var line in command.Items)
        {
            if (!quantities.TryGetValue(line.ProductId, out var inventory) || inventory.Quantity < line.Quantity)
                return Failed($"Insufficient stock for product {line.ProductId}.", conflict: true);
        }

        var saleLines = command.Items.Select(line =>
        {
            var product = products[line.ProductId];
            var amount = decimal.Round(product.SalePrice * line.Quantity, 2, MidpointRounding.AwayFromZero);
            return new { Input = line, Product = product, Amount = amount };
        }).ToArray();
        var subtotal = decimal.Round(saleLines.Sum(x => x.Amount), 2, MidpointRounding.AwayFromZero);
        var discount = decimal.Round(command.Discount, 2, MidpointRounding.AwayFromZero);
        if (discount > subtotal) return Failed("Discount cannot exceed the subtotal.");
        var total = decimal.Round(subtotal - discount, 2, MidpointRounding.AwayFromZero);
        if (command.PaymentAmount > total) return Failed("Payment amount cannot exceed the sale total.");

        var receiptNumber = $"{DateTimeOffset.UtcNow:yyyyMMddHHmmss}-{RandomNumberGenerator.GetInt32(0, 1_000_000):D6}";
        var sale = new Sale
        {
            BusinessId = businessId,
            BranchId = branchId,
            ReceiptNumber = receiptNumber,
            IdempotencyKey = idempotencyKey,
            IdempotencyFingerprint = fingerprint,
            CurrencyCode = business.CurrencyCode,
            Subtotal = subtotal,
            Discount = discount,
            Total = total,
            CreatedBy = userId,
            Items = saleLines.Select(x => new SaleItem
            {
                ProductId = x.Product.Id,
                ProductName = x.Product.Name,
                Quantity = x.Input.Quantity,
                UnitPrice = x.Product.SalePrice,
                LineTotal = x.Amount
            }).ToList(),
            Payments = command.PaymentAmount > 0
                ? new List<Payment> { new() { Method = command.PaymentMethod, Amount = command.PaymentAmount, CurrencyCode = business.CurrencyCode } }
                : new List<Payment>()
        };

        db.Sales.Add(sale);
        foreach (var line in saleLines)
        {
            var stock = quantities[line.Input.ProductId];
            stock.Quantity -= line.Input.Quantity;
            db.StockMovements.Add(new StockMovement
            {
                BusinessId = businessId,
                BranchId = branchId,
                ProductId = line.Product.Id,
                Type = StockMovementType.Sale,
                Quantity = -line.Input.Quantity,
                Reference = receiptNumber,
                UserId = userId
            });
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(true, false, null, sale.Id, sale.ReceiptNumber, sale.Total, false);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            return await FindConflictAsync(businessId, branchId, idempotencyKey, fingerprint, ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            return await FindConflictAsync(businessId, branchId, idempotencyKey, fingerprint, ct);
        }
    }

    private async Task<CompleteSaleResult> FindConflictAsync(Guid businessId, Guid branchId, string key, string fingerprint, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        var existing = await db.Sales.AsNoTracking()
            .SingleOrDefaultAsync(x => x.BusinessId == businessId && x.BranchId == branchId && x.IdempotencyKey == key, ct);
        return existing is null
            ? Failed("Stock changed concurrently. Reload inventory and retry with the same idempotency key.", conflict: true)
            : ReplayOrConflict(existing, fingerprint);
    }

    private static CompleteSaleResult ReplayOrConflict(Sale sale, string fingerprint) =>
        sale.IdempotencyFingerprint == fingerprint
            ? new(true, false, null, sale.Id, sale.ReceiptNumber, sale.Total, true)
            : Failed("This idempotency key was already used for a different sale.", conflict: true);

    private static CompleteSaleResult Failed(string error, bool conflict = false) =>
        new(false, conflict, error, null, null, null, false);

    private static string MakeFingerprint(CompleteSaleCommand command)
    {
        var normalized = string.Join('|',
            command.Discount.ToString("0.00", CultureInfo.InvariantCulture),
            command.PaymentMethod,
            command.PaymentAmount.ToString("0.00", CultureInfo.InvariantCulture),
            string.Join(';', command.Items.OrderBy(x => x.ProductId)
                .Select(x => $"{x.ProductId:N}:{x.Quantity.ToString("0.###", CultureInfo.InvariantCulture)}")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }
}
