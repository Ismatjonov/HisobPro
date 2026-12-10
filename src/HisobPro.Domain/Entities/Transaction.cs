using HisobPro.Domain.Common;

namespace HisobPro.Domain.Entities;

public class Transaction : BaseEntity
{
    public DateTimeOffset TransactionDate { get; set; } = DateTimeOffset.UtcNow;
    public string Description { get; set; } = string.Empty;
    public List<TransactionLine> Lines { get; set; } = new();
}