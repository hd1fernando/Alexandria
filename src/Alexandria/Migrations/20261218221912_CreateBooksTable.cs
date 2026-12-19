using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261218221912, "Cria a tabela Books")]
public class CreateBooksTable : Migration
{
    public override void Up()
    {
        Create.Table("Books")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Title").AsString().NotNullable()
            .WithColumn("Summary").AsString(500).NotNullable()
            .WithColumn("TableOfContents").AsString().Nullable()
            .WithColumn("Price").AsDecimal(18, 2).NotNullable()
            .WithColumn("Pages").AsInt32().NotNullable()
            .WithColumn("Isbn").AsString().NotNullable()
            .WithColumn("PublicationDate").AsDateTimeOffset().NotNullable()
            .WithColumn("CategoryId").AsInt64().NotNullable()
            .WithColumn("AuthorId").AsInt64().NotNullable();

        Create.Index("UX_Books_Title")
            .OnTable("Books")
            .OnColumn("Title")
            .Ascending()
            .WithOptions()
            .Unique();

        Create.Index("UX_Books_Isbn")
            .OnTable("Books")
            .OnColumn("Isbn")
            .Ascending()
            .WithOptions()
            .Unique();

        Create.ForeignKey("FK_Books_Categories")
            .FromTable("Books").ForeignColumn("CategoryId")
            .ToTable("Categories").PrimaryColumn("Id");

        Create.ForeignKey("FK_Books_Authors")
            .FromTable("Books").ForeignColumn("AuthorId")
            .ToTable("Authors").PrimaryColumn("Id");
    }

    public override void Down()
    {
        Delete.Index("UX_Books_Title").OnTable("Books");
        Delete.Index("UX_Books_Isbn").OnTable("Books");
        Delete.Table("Books");
    }
}
