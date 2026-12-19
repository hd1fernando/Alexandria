namespace Alexandria.Models;

public class BookResponse
{
    public long Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Summary { get; init; } = string.Empty;
    public string? TableOfContents { get; init; }
    public decimal Price { get; init; }
    public int Pages { get; init; }
    public string Isbn { get; init; } = string.Empty;
    public DateTimeOffset PublicationDate { get; init; }
    public long CategoryId { get; init; }
    public long AuthorId { get; init; }
}
