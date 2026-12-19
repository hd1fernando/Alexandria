namespace Alexandria.Data.Entities;

public class Book
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? TableOfContents { get; set; }
    public decimal Price { get; set; }
    public int Pages { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public DateTimeOffset PublicationDate { get; set; }
    public long CategoryId { get; set; }
    public long AuthorId { get; set; }
    public Category Category { get; set; } = null!;
    public Author Author { get; set; } = null!;
}
