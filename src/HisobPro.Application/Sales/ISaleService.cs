namespace HisobPro.Application.Sales;

public interface ISaleService
{
    Task<CompleteSaleResult> CompleteAsync(Guid businessId, Guid branchId, string idempotencyKey,
        string userId, CompleteSaleCommand command, CancellationToken ct);
}

public sealed record SaleLineCommand(Guid ProductId, decimal Quantity);
public sealed record CompleteSaleCommand(decimal Discount, string PaymentMethod, decimal PaymentAmount,
    IReadOnlyList<SaleLineCommand> Items);
public sealed record CompleteSaleResult(bool Succeeded, bool Conflict, string? Error, Guid? SaleId,
    string? ReceiptNumber, decimal? Total, bool Replayed);
