using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261218210447, "Adiciona unicidade no email dos autores")]
public class AddUniqueEmailToAuthors : Migration
{
    public override void Up()
    {
        Create.Index("UX_Authors_Email")
            .OnTable("Authors")
            .OnColumn("Email")
            .Ascending()
            .WithOptions()
            .Unique();
    }

    public override void Down()
    {
        Delete.Index("UX_Authors_Email").OnTable("Authors");
    }
}
