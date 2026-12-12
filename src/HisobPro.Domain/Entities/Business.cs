using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public class Business : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string CurrencyCode { get; set; } = "TJS";
    public decimal InitialCashBalance { get; set; }
    public decimal InitialBankBalance { get; set; }
    public string? InviteCodeHash { get; set; }
    public DateTimeOffset? InviteCodeExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<BusinessMember> Members { get; set; }
        = new List<BusinessMember>();

    public ICollection<Product> Products { get; set; }
        = new List<Product>();
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
}
