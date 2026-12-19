using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class PurchaseCartRequest
{
    [Required(ErrorMessage = "Total is required")]
    public decimal? Total { get; set; }

    [Required(ErrorMessage = "Items are required")]
    [MinLength(1, ErrorMessage = "Cart must contain at least one item")]
    public List<PurchaseCartItemRequest>? Items { get; set; }
}
