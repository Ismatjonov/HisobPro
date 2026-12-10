using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public sealed class Purchase : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public string? SupplierName { get; set; }
    public string? InvoiceNumber { get; set; }
    public string CurrencyCode { get; set; } = "TJS";
    public decimal Total { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public ICollection<PurchaseItem> Items { get; set; } = new List<PurchaseItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
