using HisobPro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HisobPro.Infrastructure.Configurations;

public sealed class BusinessConfiguration : IEntityTypeConfiguration<Business>
{
    public void Configure(EntityTypeBuilder<Business> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.OwnerId).HasMaxLength(36).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.PhoneNumber).HasMaxLength(32);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.InviteCodeHash).HasMaxLength(128);
        builder.HasIndex(x => x.InviteCodeHash).IsUnique().HasFilter("[InviteCodeHash] IS NOT NULL");
        builder.HasMany(x => x.Members).WithOne(x => x.Business).HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Products).WithOne(x => x.Business).HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BusinessMemberConfiguration : IEntityTypeConfiguration<BusinessMember>
{
    public void Configure(EntityTypeBuilder<BusinessMember> builder)
    {
        builder.Property(x => x.UserId).HasMaxLength(36).IsRequired();
        builder.HasIndex(x => new { x.BusinessId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.UserId);
    }
}

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Type).HasConversion<int>();
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.PhoneNumber).HasMaxLength(32);
        builder.HasIndex(x => new { x.BusinessId, x.Name }).IsUnique();
        builder.HasOne(x => x.Business).WithMany(x => x.Branches).HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BranchMemberConfiguration : IEntityTypeConfiguration<BranchMember>
{
    public void Configure(EntityTypeBuilder<BranchMember> builder)
    {
        builder.Property(x => x.UserId).HasMaxLength(36).IsRequired();
        builder.HasIndex(x => new { x.BranchId, x.UserId }).IsUnique();
        builder.HasOne(x => x.Branch).WithMany(x => x.Members).HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(p => p.PurchasePrice).HasPrecision(18, 2);
        builder.Property(p => p.SalePrice).HasPrecision(18, 2);
        builder.Property(p => p.MinimumStockLevel).HasPrecision(18, 3);
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.SKU).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Barcode).HasMaxLength(64);
        builder.Property(p => p.Category).HasMaxLength(100);
        builder.HasIndex(p => new { p.BusinessId, p.SKU }).IsUnique();
        builder.HasIndex(p => new { p.BusinessId, p.Barcode }).IsUnique().HasFilter("[Barcode] IS NOT NULL");
    }
}

public sealed class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => new { x.BusinessId, x.Name }).IsUnique();
        builder.HasOne(x => x.Business).WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BranchInventoryConfiguration : IEntityTypeConfiguration<BranchInventory>
{
    public void Configure(EntityTypeBuilder<BranchInventory> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasIndex(x => new { x.BranchId, x.ProductId }).IsUnique();
        builder.HasOne(x => x.Branch).WithMany(x => x.Inventory).HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Product).WithMany(x => x.BranchInventories).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UserId).HasMaxLength(36).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(160);
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.ProductId, x.CreatedAt });
    }
}

public sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.Property(x => x.ReceiptNumber).HasMaxLength(32).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(x => x.IdempotencyFingerprint).HasMaxLength(64).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(36).IsRequired();
        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.Discount).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.BusinessId, x.ReceiptNumber }).IsUnique();
        builder.HasIndex(x => new { x.BusinessId, x.BranchId, x.CreatedAt });
    }
}

public sealed class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.HasOne(x => x.Sale).WithMany(x => x.Items).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(x => x.Method).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasOne(x => x.Sale).WithMany(x => x.Payments).HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Purchase).WithMany(x => x.Payments).HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_Payments_OneSource", "([SaleId] IS NOT NULL AND [PurchaseId] IS NULL) OR ([SaleId] IS NULL AND [PurchaseId] IS NOT NULL)"));
    }
}

public sealed class PurchaseConfiguration : IEntityTypeConfiguration<HisobPro.Domain.Entities.Purchase>
{
    public void Configure(EntityTypeBuilder<HisobPro.Domain.Entities.Purchase> builder)
    {
        builder.Property(x => x.SupplierName).HasMaxLength(160);
        builder.Property(x => x.InvoiceNumber).HasMaxLength(64);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Total).HasPrecision(18, 2);
        builder.Property(x => x.CreatedBy).HasMaxLength(36).IsRequired();
        builder.HasIndex(x => new { x.BusinessId, x.CreatedAt });
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PurchaseItemConfiguration : IEntityTypeConfiguration<HisobPro.Domain.Entities.PurchaseItem>
{
    public void Configure(EntityTypeBuilder<HisobPro.Domain.Entities.PurchaseItem> builder)
    {
        builder.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitCost).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.HasOne(x => x.Purchase).WithMany(x => x.Items).HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ProductId);
    }
}
