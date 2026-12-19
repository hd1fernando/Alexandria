using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreateCouponRequest
{
    [Required(ErrorMessage = "Code is required")]
    public string? Code { get; set; }

    [Required(ErrorMessage = "Discount percentage is required")]
    public decimal? DiscountPercentage { get; set; }

    [Required(ErrorMessage = "Expiration date is required")]
    public DateTimeOffset? ExpirationDate { get; set; }
}
