namespace Alexandria.Models;

public class PurchaseItemResponse
{
    public long BookId { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}
