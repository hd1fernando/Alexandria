using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261219183208, "Cria as tabelas Countries e States")]
public class CreateCountriesAndStatesTables : Migration
{
    public override void Up()
    {
        Create.Table("Countries")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Name").AsString().NotNullable();

        Create.Index("UX_Countries_Name")
            .OnTable("Countries")
            .OnColumn("Name")
            .Ascending()
            .WithOptions()
            .Unique();

        Create.Table("States")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Name").AsString().NotNullable()
            .WithColumn("CountryId").AsInt64().NotNullable();

        Create.Index("UX_States_Name")
            .OnTable("States")
            .OnColumn("Name")
            .Ascending()
            .WithOptions()
            .Unique();

        Create.ForeignKey("FK_States_Countries")
            .FromTable("States").ForeignColumn("CountryId")
            .ToTable("Countries").PrimaryColumn("Id");
    }

    public override void Down()
    {
        Delete.Index("UX_States_Name").OnTable("States");
        Delete.Table("States");
        Delete.Index("UX_Countries_Name").OnTable("Countries");
        Delete.Table("Countries");
    }
}
