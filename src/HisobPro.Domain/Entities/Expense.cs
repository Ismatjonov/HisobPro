using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public sealed class Expense : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "TJS";
    public string PaymentMethod { get; set; } = "Cash";
    public DateOnly ExpenseDate { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public bool IsVoided { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
}
