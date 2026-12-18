using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data;

/// <summary>
/// DbContext principal para a API Alexandria.
/// </summary>
public class AlexandriaDbContext : DbContext
{
    public DbSet<Author> Authors => Set<Author>();

    /// <summary>
    /// Inicializa uma nova instância do <see cref="AlexandriaDbContext"/>.
    /// </summary>
    /// <param name="options">Opções de configuração do DbContext.</param>
    public AlexandriaDbContext(DbContextOptions<AlexandriaDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Configuração do modelo de dados.
    /// </summary>
    /// <param name="modelBuilder">Construtor do modelo.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Author>(entity =>
        {
            entity.ToTable("Authors");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Name).IsRequired();
            entity.Property(a => a.Email).IsRequired();
            entity.Property(a => a.Description).IsRequired().HasMaxLength(400);
            entity.Property(a => a.RegisteredAt).IsRequired().HasColumnType("timestamp with time zone");
        });
    }
}
