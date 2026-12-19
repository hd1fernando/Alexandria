namespace Alexandria.Data.Entities;

public class PurchaseItem
{
    public long Id { get; set; }
    public long PurchaseId { get; set; }
    public long BookId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public Purchase Purchase { get; set; } = null!;
    public Book Book { get; set; } = null!;
}
