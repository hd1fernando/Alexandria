using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreatePurchaseRequest
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Email must be in a valid format")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "First name is required")]
    public string? FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required")]
    public string? LastName { get; set; }

    [Required(ErrorMessage = "Document is required")]
    public string? Document { get; set; }

    [Required(ErrorMessage = "Address is required")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Address complement is required")]
    public string? AddressComplement { get; set; }

    [Required(ErrorMessage = "City is required")]
    public string? City { get; set; }

    [Required(ErrorMessage = "Country is required")]
    public long? CountryId { get; set; }

    public long? StateId { get; set; }

    [Required(ErrorMessage = "Phone number is required")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "ZIP code is required")]
    public string? ZipCode { get; set; }

    public string? CouponCode { get; set; }
}
