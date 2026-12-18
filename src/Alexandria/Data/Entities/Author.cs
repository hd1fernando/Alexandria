namespace Alexandria.Data.Entities;

public class Author
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset RegisteredAt { get; set; }
}
