using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class FinalizePurchaseRequest : CreatePurchaseRequest
{
    [Required(ErrorMessage = "Cart is required")]
    public PurchaseCartRequest? Cart { get; set; }
}
