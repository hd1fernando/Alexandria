namespace Alexandria.Models;

public class PurchaseResponse
{
    public string Status { get; init; } = "Initiated";
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Document { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string AddressComplement { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public long CountryId { get; init; }
    public long? StateId { get; init; }
    public string PhoneNumber { get; init; } = string.Empty;
    public string ZipCode { get; init; } = string.Empty;
    public bool CouponApplied { get; init; }
    public PurchaseCouponResponse? Coupon { get; init; }
}
