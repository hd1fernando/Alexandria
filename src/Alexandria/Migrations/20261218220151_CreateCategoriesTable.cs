using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261218220151, "Cria a tabela Categories")]
public class CreateCategoriesTable : Migration
{
    public override void Up()
    {
        Create.Table("Categories")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Name").AsString().NotNullable();

        Create.Index("UX_Categories_Name")
            .OnTable("Categories")
            .OnColumn("Name")
            .Ascending()
            .WithOptions()
            .Unique();
    }

    public override void Down()
    {
        Delete.Index("UX_Categories_Name").OnTable("Categories");
        Delete.Table("Categories");
    }
}
