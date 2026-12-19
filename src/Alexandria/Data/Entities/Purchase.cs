namespace Alexandria.Data.Entities;

public class Purchase
{
    public long Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Document { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string AddressComplement { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public long CountryId { get; set; }
    public long? StateId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public long? CouponId { get; set; }
    public string? CouponCode { get; set; }
    public decimal? CouponDiscountPercentage { get; set; }
    public DateTimeOffset? CouponExpirationDate { get; set; }
    public decimal? FinalTotal { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Country Country { get; set; } = null!;
    public State? State { get; set; }
    public Coupon? Coupon { get; set; }
    public List<PurchaseItem> Items { get; set; } = [];
}
