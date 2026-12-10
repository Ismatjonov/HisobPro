using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? Category { get; set; }
    public string? Description { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    // Kept for compatibility with the original schema; live stock comes from BranchInventory.
    public int StockQuantity { get; set; }
    public decimal MinimumStockLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid BusinessId { get; set; }
    public Business? Business { get; set; } = null;
    public ICollection<BranchInventory> BranchInventories { get; set; } = new List<BranchInventory>();
}
