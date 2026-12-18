using FluentMigrator.Runner;
using FluentMigrator.Runner.Initialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Alexandria.Configuration;

/// <summary>
/// Configuração centralizada para execução de migrations do banco de dados.
/// </summary>
public static class DatabaseConfig
{
    /// <summary>
    /// Configura o runner do FluentMigrator no container de DI.
    /// </summary>
    /// <param name="services">Coleção de serviços.</param>
    /// <param name="connectionString">String de conexão com o banco de dados.</param>
    /// <returns>A coleção de serviços para encadeamento.</returns>
    public static IServiceCollection AddFluentMigrator(
        this IServiceCollection services,
        string connectionString)
    {
        services
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(DatabaseConfig).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole());

        return services;
    }

    /// <summary>
    /// Executa as migrations pendentes no banco de dados.
    /// Deve ser chamado durante o startup da aplicação.
    /// </summary>
    /// <param name="serviceProvider">Provider de serviços da aplicação.</param>
    /// <param name="logger">Logger para registrar informações da execução.</param>
    public static void RunMigrations(this IServiceProvider serviceProvider, ILogger? logger = null)
    {
        try
        {
            logger?.LogInformation("Iniciando execução das migrations...");

            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.ListMigrations();
            runner.MigrateUp();

            logger?.LogInformation("Migrations executadas com sucesso.");
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Erro ao executar migrations.");
            throw;
        }
    }

    /// <summary>
    /// Obtém a connection string da configuração com variáveis de ambiente substituídas.
    /// </summary>
    /// <param name="configuration">Configuração da aplicação.</param>
    /// <returns>A connection string configurada.</returns>
    /// <exception cref="InvalidOperationException">Lançada quando a connection string não é encontrada.</exception>
    public static string GetConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' não encontrada na configuração.");
        }

        // Substitui variáveis de ambiente na connection string
        return SubstituteEnvironmentVariables(connectionString);
    }

    /// <summary>
    /// Verifica se a execução automática de migrations está habilitada.
    /// </summary>
    /// <param name="configuration">Configuração da aplicação.</param>
    /// <returns>True se as migrations devem ser executadas automaticamente; caso contrário, false.</returns>
    /// <remarks>
    /// Por padrão, retorna true se a configuração não estiver definida.
    /// </remarks>
    public static bool IsMigrationEnabled(IConfiguration configuration)
    {
        var configValue = configuration["Database:RunMigrationsOnStartup"];
        return string.IsNullOrEmpty(configValue) || bool.Parse(configValue);
    }

    /// <summary>
    /// Substitui placeholders de variáveis de ambiente no formato ${VAR_NAME}.
    /// </summary>
    /// <param name="value">String com placeholders.</param>
    /// <returns>String com variáveis substituídas.</returns>
    private static string SubstituteEnvironmentVariables(string value)
    {
        foreach (var envVar in Environment.GetEnvironmentVariables().Keys)
        {
            var placeholder = $"${{{envVar}}}";
            if (value.Contains(placeholder))
            {
                var envValue = Environment.GetEnvironmentVariable(envVar?.ToString() ?? string.Empty);
                if (envValue != null)
                {
                    value = value.Replace(placeholder, envValue);
                }
            }
        }

        return value;
    }
}
