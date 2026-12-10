using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public sealed class ProductCategory : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
}
