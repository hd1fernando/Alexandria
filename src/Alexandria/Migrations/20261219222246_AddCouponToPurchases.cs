using FluentMigrator;

namespace Alexandria.Migrations;

[Migration(20261219222246, "Adiciona o cupom e o total final às compras")]
public class AddCouponToPurchases : Migration
{
    public override void Up()
    {
        Alter.Table("Purchases")
            .AddColumn("CouponId").AsInt64().Nullable()
            .AddColumn("CouponCode").AsString().Nullable()
            .AddColumn("CouponDiscountPercentage").AsDecimal(18, 2).Nullable()
            .AddColumn("CouponExpirationDate").AsDateTimeOffset().Nullable()
            .AddColumn("FinalTotal").AsDecimal(18, 2).Nullable();

        Create.ForeignKey("FK_Purchases_Coupons")
            .FromTable("Purchases").ForeignColumn("CouponId")
            .ToTable("Coupons").PrimaryColumn("Id");
    }

    public override void Down()
    {
        Delete.ForeignKey("FK_Purchases_Coupons").OnTable("Purchases");
        Delete.Column("FinalTotal").FromTable("Purchases");
        Delete.Column("CouponExpirationDate").FromTable("Purchases");
        Delete.Column("CouponDiscountPercentage").FromTable("Purchases");
        Delete.Column("CouponCode").FromTable("Purchases");
        Delete.Column("CouponId").FromTable("Purchases");
    }
}
