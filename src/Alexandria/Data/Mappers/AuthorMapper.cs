using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Alexandria.Data.Mappers;

public class AuthorMapper : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.ToTable("Authors");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).IsRequired();
        builder.Property(a => a.Email).IsRequired();
        builder.HasIndex(a => a.Email).IsUnique();
        builder.Property(a => a.Description).IsRequired().HasMaxLength(400);
        builder.Property(a => a.RegisteredAt).IsRequired().HasColumnType("timestamp with time zone");
    }
}
