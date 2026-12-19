using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class PurchaseCartItemRequest
{
    [Required(ErrorMessage = "BookId is required")]
    public long? BookId { get; set; }

    [Required(ErrorMessage = "Quantity is required")]
    public int? Quantity { get; set; }
}
