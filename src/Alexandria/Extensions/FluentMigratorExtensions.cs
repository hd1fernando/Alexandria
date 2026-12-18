// This file is intentionally left minimal.
// FluentMigrator configuration is now consolidated in Alexandria.Configuration.DatabaseConfig.
// See: src/Alexandria/Configuration/DatabaseConfig.cs

namespace Alexandria.Extensions;

/// <summary>
/// FluentMigrator extension methods have been moved to DatabaseConfig for consolidation.
/// Use Alexandria.Configuration.DatabaseConfig for migration configuration.
/// </summary>
[Obsolete("Use Alexandria.Configuration.DatabaseConfig instead. This class will be removed in a future version.")]
public static class FluentMigratorExtensions
{
    // All extension methods have been moved to DatabaseConfig class.
    // This file is kept for backwards compatibility and will be removed in a future version.
}
