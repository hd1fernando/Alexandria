using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alexandria.Data.Mappers;

public class PurchaseMapper : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("Purchases");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Status).IsRequired().HasMaxLength(50);
        builder.Property(p => p.Email).IsRequired();
        builder.Property(p => p.FirstName).IsRequired();
        builder.Property(p => p.LastName).IsRequired();
        builder.Property(p => p.Document).IsRequired();
        builder.Property(p => p.Address).IsRequired();
        builder.Property(p => p.AddressComplement).IsRequired();
        builder.Property(p => p.City).IsRequired();
        builder.Property(p => p.CountryId).IsRequired();
        builder.Property(p => p.PhoneNumber).IsRequired();
        builder.Property(p => p.ZipCode).IsRequired();
        builder.Property(p => p.Total).IsRequired().HasPrecision(18, 2);
        builder.Property(p => p.CouponDiscountPercentage).HasPrecision(18, 2);
        builder.Property(p => p.CouponExpirationDate).HasColumnType("timestamp with time zone");
        builder.Property(p => p.FinalTotal).HasPrecision(18, 2);
        builder.Property(p => p.CreatedAt).IsRequired().HasColumnType("timestamp with time zone");
        builder.HasOne(p => p.Country)
            .WithMany()
            .HasForeignKey(p => p.CountryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.State)
            .WithMany()
            .HasForeignKey(p => p.StateId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Coupon)
            .WithMany()
            .HasForeignKey(p => p.CouponId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(p => p.Items)
            .WithOne(i => i.Purchase)
            .HasForeignKey(i => i.PurchaseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
