using HisobPro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HisobPro.Infrastructure.Configurations;

public class TransactionLineConfiguration
    : IEntityTypeConfiguration<TransactionLine>
{
    public void Configure(EntityTypeBuilder<TransactionLine> builder)
    {
        builder.Property(t => t.Debit)
            .HasPrecision(18, 2);

        builder.Property(t => t.Credit)
            .HasPrecision(18, 2);
    }
}