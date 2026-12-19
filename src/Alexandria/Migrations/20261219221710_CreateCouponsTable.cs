using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261219221710, "Cria a tabela Coupons")]
public class CreateCouponsTable : Migration
{
    public override void Up()
    {
        Create.Table("Coupons")
            .WithColumn("Id").AsInt64().PrimaryKey().Identity()
            .WithColumn("Code").AsString().NotNullable()
            .WithColumn("DiscountPercentage").AsDecimal(18, 2).NotNullable()
            .WithColumn("ExpirationDate").AsDateTimeOffset().NotNullable();

        Create.Index("UX_Coupons_Code")
            .OnTable("Coupons")
            .OnColumn("Code")
            .Ascending()
            .WithOptions()
            .Unique();
    }

    public override void Down()
    {
        Delete.Index("UX_Coupons_Code").OnTable("Coupons");
        Delete.Table("Coupons");
    }
}
