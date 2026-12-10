using HisobPro.Domain.Common;
using HisobPro.Domain.Emuns;

namespace HisobPro.Domain.Entities;

public class StockMovement : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public StockMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public string? Reference { get; set; }
    public string UserId { get; set; } = string.Empty;
}
