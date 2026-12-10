using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public class BranchInventory : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal Quantity { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
