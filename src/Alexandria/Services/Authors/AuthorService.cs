using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Models;

namespace Alexandria.Services.Authors;

public class AuthorService : IAuthorService
{
    private readonly IAuthorRepository _authorRepository;

    public AuthorService(IAuthorRepository authorRepository)
    {
        _authorRepository = authorRepository;
    }

    public async Task<AuthorResponse> CreateAsync(CreateAuthorRequest request, CancellationToken cancellationToken)
    {
        var author = new Author
        {
            Name = request.Name!.Trim(),
            Email = request.Email!.Trim(),
            Description = request.Description!,
            RegisteredAt = DateTimeOffset.UtcNow
        };

        await _authorRepository.AddAsync(author, cancellationToken);

        return new AuthorResponse
        {
            Id = author.Id,
            Name = author.Name,
            Email = author.Email,
            Description = author.Description,
            RegisteredAt = author.RegisteredAt
        };
    }
}
