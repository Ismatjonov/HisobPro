using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public class Sale : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string IdempotencyFingerprint { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "TJS";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
