using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alexandria.Data.Mappers;

public class BookMapper : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Title).IsRequired();
        builder.HasIndex(b => b.Title).IsUnique();
        builder.Property(b => b.Summary).IsRequired().HasMaxLength(500);
        builder.Property(b => b.Price).IsRequired().HasPrecision(18, 2);
        builder.Property(b => b.Pages).IsRequired();
        builder.Property(b => b.Isbn).IsRequired();
        builder.HasIndex(b => b.Isbn).IsUnique();
        builder.Property(b => b.PublicationDate).IsRequired().HasColumnType("timestamp with time zone");
        builder.HasOne(b => b.Category)
            .WithMany()
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Author)
            .WithMany()
            .HasForeignKey(b => b.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
