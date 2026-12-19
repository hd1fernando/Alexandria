namespace Alexandria.Models;

public class PurchaseCouponResponse
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public decimal DiscountPercentage { get; init; }
    public DateTimeOffset ExpirationDate { get; init; }
}
