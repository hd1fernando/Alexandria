namespace Alexandria.Models;

public class AuthorResponse
{
    public long Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTimeOffset RegisteredAt { get; init; }
}
