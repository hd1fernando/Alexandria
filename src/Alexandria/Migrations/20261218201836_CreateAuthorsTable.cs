using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261218201836, "Cria a tabela Authors")]
public class CreateAuthorsTable : Migration
{
    public override void Up()
    {
        Create.Table("Authors")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Name").AsString().NotNullable()
            .WithColumn("Email").AsString().NotNullable()
            .WithColumn("Description").AsString(400).NotNullable()
            .WithColumn("RegisteredAt").AsDateTimeOffset().NotNullable();
    }

    public override void Down()
    {
        Delete.Table("Authors");
    }
}
