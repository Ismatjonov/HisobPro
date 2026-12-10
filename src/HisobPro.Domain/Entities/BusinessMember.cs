using HisobPro.Domain.Common;
using HisobPro.Domain.Emuns;


namespace HisobPro.Domain.Entities;

public class BusinessMember : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public Guid BusinessId { get; set; }
    public BusinessRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public Business? Business { get; set; } = null;
}
