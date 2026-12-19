using System.ComponentModel.DataAnnotations;

namespace Alexandria.Models;

public class CreateBookRequest
{
    [Required(ErrorMessage = "Title is required")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Summary is required")]
    [MaxLength(500, ErrorMessage = "Summary must not exceed 500 characters")]
    public string? Summary { get; set; }

    public string? TableOfContents { get; set; }

    [Required(ErrorMessage = "Price is required")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Pages is required")]
    public int? Pages { get; set; }

    [Required(ErrorMessage = "ISBN is required")]
    public string? Isbn { get; set; }

    [Required(ErrorMessage = "Publication date is required")]
    public DateTimeOffset? PublicationDate { get; set; }

    [Required(ErrorMessage = "Category is required")]
    public long? CategoryId { get; set; }

    [Required(ErrorMessage = "Author is required")]
    public long? AuthorId { get; set; }
}
