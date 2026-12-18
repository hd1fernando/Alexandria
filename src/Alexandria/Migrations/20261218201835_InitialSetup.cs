using FluentMigrator;

namespace Alexandria.Migrations;

/// <summary>
/// Migration inicial de exemplo para validar a configuração do FluentMigrator.
/// Cria uma tabela simples para verificar se as migrations estão funcionando corretamente.
/// </summary>
[Migration(20261218201835, "Cria a tabela MigrationLog")]
public class InitialSetup : Migration
{
    public override void Up()
    {
        // Cria tabela de exemplo para validar configuração do FluentMigrator
        // Esta tabela será expandida ou removida conforme as entidades forem criadas
        Create.Table("MigrationLog")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("MigrationName").AsString(255).NotNullable()
            .WithColumn("AppliedAt").AsDateTime().NotNullable().WithDefault(SystemMethods.CurrentDateTime);
    }

    public override void Down()
    {
        Delete.Table("MigrationLog");
    }
}
