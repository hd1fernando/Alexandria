using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data;

/// <summary>
/// DbContext principal para a API Alexandria.
/// </summary>
public class AlexandriaDbContext : DbContext
{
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

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AlexandriaDbContext).Assembly);
    }
}
