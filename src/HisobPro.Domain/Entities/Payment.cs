using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid? SaleId { get; set; }
    public Sale? Sale { get; set; }
    public Guid? PurchaseId { get; set; }
    public Purchase? Purchase { get; set; }
    public string Method { get; set; } = "Cash";
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "TJS";
}
