using System.Data;
using HisobPro.Application.Inventory;
using HisobPro.Domain.Emuns;
using HisobPro.Domain.Entities;
using HisobPro.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HisobPro.Infrastructure.Services;

public sealed class InventoryService(ApplicationDbContext db) : IInventoryService
{
    public async Task<StockOperationResult> ChangeAsync(Guid businessId, Guid branchId, Guid productId,
        decimal delta, StockMovementType type, string userId, string? reference, CancellationToken ct)
    {
        if (delta == 0 || decimal.Round(delta, 3) != delta ||
            type is not (StockMovementType.Receipt or StockMovementType.Adjustment or StockMovementType.OpeningBalance))
            return new(false, "Invalid quantity or movement type.", 0);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var branchAndProductExist = await db.Branches.AnyAsync(x => x.Id == branchId && x.BusinessId == businessId && x.IsActive, ct)
            && await db.Products.AnyAsync(x => x.Id == productId && x.BusinessId == businessId && x.IsActive, ct);
        if (!branchAndProductExist) return new(false, "Branch or product not found.", 0);

        var inventory = await db.BranchInventories.SingleOrDefaultAsync(x => x.BranchId == branchId && x.ProductId == productId, ct);
        if (inventory is null)
        {
            inventory = new BranchInventory { BranchId = branchId, ProductId = productId };
            db.BranchInventories.Add(inventory);
        }
        if (inventory.Quantity + delta < 0) return new(false, "Insufficient stock.", inventory.Quantity);

        inventory.Quantity += delta;
        db.StockMovements.Add(new StockMovement
        {
            BusinessId = businessId,
            BranchId = branchId,
            ProductId = productId,
            Type = type,
            Quantity = delta,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim()[..Math.Min(reference.Trim().Length, 160)],
            UserId = userId
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(true, null, inventory.Quantity);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            return new(false, "Stock changed concurrently. Reload and retry.", inventory.Quantity - delta);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            return new(false, "Stock could not be updated. Reload and retry.", inventory.Quantity - delta);
        }
    }

    public async Task<StockTransferResult> TransferAsync(Guid businessId, Guid fromBranchId, Guid toBranchId,
        Guid productId, decimal quantity, string userId, CancellationToken ct)
    {
        if (fromBranchId == toBranchId || quantity <= 0 || decimal.Round(quantity, 3) != quantity)
            return new(false, "Choose two different branches and a positive quantity with at most three decimal places.", 0, 0);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var branchesExist = await db.Branches.CountAsync(
            x => (x.Id == fromBranchId || x.Id == toBranchId) && x.BusinessId == businessId && x.IsActive, ct) == 2;
        var productExists = await db.Products.AnyAsync(x => x.Id == productId && x.BusinessId == businessId && x.IsActive, ct);
        if (!branchesExist || !productExists) return new(false, "Branch or product not found.", 0, 0);

        var inventories = await db.BranchInventories
            .Where(x => (x.BranchId == fromBranchId || x.BranchId == toBranchId) && x.ProductId == productId)
            .ToListAsync(ct);
        var source = inventories.SingleOrDefault(x => x.BranchId == fromBranchId);
        if (source is null || source.Quantity < quantity)
            return new(false, "Insufficient stock at the source branch.", source?.Quantity ?? 0, 0);

        var target = inventories.SingleOrDefault(x => x.BranchId == toBranchId);
        if (target is null)
        {
            target = new BranchInventory { BranchId = toBranchId, ProductId = productId };
            db.BranchInventories.Add(target);
        }

        source.Quantity -= quantity;
        target.Quantity += quantity;
        var transferRef = $"transfer:{Guid.NewGuid():N}";
        db.StockMovements.AddRange(
            new StockMovement
            {
                BusinessId = businessId, BranchId = fromBranchId, ProductId = productId,
                Type = StockMovementType.TransferOut, Quantity = -quantity, Reference = transferRef, UserId = userId
            },
            new StockMovement
            {
                BusinessId = businessId, BranchId = toBranchId, ProductId = productId,
                Type = StockMovementType.TransferIn, Quantity = quantity, Reference = transferRef, UserId = userId
            });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new(true, null, source.Quantity, target.Quantity);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            return new(false, "Stock changed concurrently. Reload and retry.", 0, 0);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            return new(false, "Transfer could not be completed. Reload and retry.", 0, 0);
        }
    }
}
