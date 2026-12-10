using HisobPro.Domain.Common;
using HisobPro.Domain.Emuns;

namespace HisobPro.Domain.Entities;

public class Branch : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public BranchType Type { get; set; } = BranchType.Retail;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<BranchMember> Members { get; set; } = new List<BranchMember>();
    public ICollection<BranchInventory> Inventory { get; set; } = new List<BranchInventory>();
}
