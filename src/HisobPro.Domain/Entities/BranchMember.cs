using HisobPro.Domain.Common;
using HisobPro.Domain.Emuns;

namespace HisobPro.Domain.Entities;

public class BranchMember : BaseEntity
{
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public BranchRole Role { get; set; }
    public bool IsActive { get; set; } = true;
}
