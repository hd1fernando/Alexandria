namespace Alexandria.Data.Entities;

public class Coupon
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal DiscountPercentage { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }
}
