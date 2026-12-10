using HisobPro.Domain.Emuns;

namespace HisobPro.Application.Inventory;

public interface IInventoryService
{
    Task<StockOperationResult> ChangeAsync(Guid businessId, Guid branchId, Guid productId, decimal delta,
        StockMovementType type, string userId, string? reference, CancellationToken ct);

    Task<StockTransferResult> TransferAsync(Guid businessId, Guid fromBranchId, Guid toBranchId,
        Guid productId, decimal quantity, string userId, CancellationToken ct);
}

public sealed record StockOperationResult(bool Succeeded, string? Error, decimal Quantity);
public sealed record StockTransferResult(bool Succeeded, string? Error, decimal FromQuantity, decimal ToQuantity);
