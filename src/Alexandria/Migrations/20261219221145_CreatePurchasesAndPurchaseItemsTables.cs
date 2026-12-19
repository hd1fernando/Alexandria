using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261219221145, "Cria as tabelas Purchases e PurchaseItems")]
public class CreatePurchasesAndPurchaseItemsTables : Migration
{
    public override void Up()
    {
        Create.Table("Purchases")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Status").AsString(50).NotNullable()
            .WithColumn("Email").AsString().NotNullable()
            .WithColumn("FirstName").AsString().NotNullable()
            .WithColumn("LastName").AsString().NotNullable()
            .WithColumn("Document").AsString().NotNullable()
            .WithColumn("Address").AsString().NotNullable()
            .WithColumn("AddressComplement").AsString().NotNullable()
            .WithColumn("City").AsString().NotNullable()
            .WithColumn("CountryId").AsInt64().NotNullable()
            .WithColumn("StateId").AsInt64().Nullable()
            .WithColumn("PhoneNumber").AsString().NotNullable()
            .WithColumn("ZipCode").AsString().NotNullable()
            .WithColumn("Total").AsDecimal(18, 2).NotNullable()
            .WithColumn("CreatedAt").AsDateTimeOffset().NotNullable();

        Create.Table("PurchaseItems")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("PurchaseId").AsInt64().NotNullable()
            .WithColumn("BookId").AsInt64().NotNullable()
            .WithColumn("Quantity").AsInt32().NotNullable()
            .WithColumn("UnitPrice").AsDecimal(18, 2).NotNullable();

        Create.ForeignKey("FK_Purchases_Countries")
            .FromTable("Purchases").ForeignColumn("CountryId")
            .ToTable("Countries").PrimaryColumn("Id");

        Create.ForeignKey("FK_Purchases_States")
            .FromTable("Purchases").ForeignColumn("StateId")
            .ToTable("States").PrimaryColumn("Id");

        Create.ForeignKey("FK_PurchaseItems_Purchases")
            .FromTable("PurchaseItems").ForeignColumn("PurchaseId")
            .ToTable("Purchases").PrimaryColumn("Id");

        Create.ForeignKey("FK_PurchaseItems_Books")
            .FromTable("PurchaseItems").ForeignColumn("BookId")
            .ToTable("Books").PrimaryColumn("Id");
    }

    public override void Down()
    {
        Delete.Table("PurchaseItems");
        Delete.Table("Purchases");
    }
}
