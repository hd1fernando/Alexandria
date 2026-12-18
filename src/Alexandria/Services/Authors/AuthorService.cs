using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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
        var email = request.Email!.Trim();

        if (await _authorRepository.ExistsByEmailAsync(email, cancellationToken))
        {
            throw CreateDuplicateEmailException();
        }

        var author = new Author
        {
            Name = request.Name!.Trim(),
            Email = email,
            Description = request.Description!,
            RegisteredAt = DateTimeOffset.UtcNow
        };

        try
        {
            await _authorRepository.AddAsync(author, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_Authors_Email"
        })
        {
            throw CreateDuplicateEmailException();
        }

        return new AuthorResponse
        {
            Id = author.Id,
            Name = author.Name,
            Email = author.Email,
            Description = author.Description,
            RegisteredAt = author.RegisteredAt
        };
    }

    private static ValidationException CreateDuplicateEmailException()
    {
        return new ValidationException("Email", "An author with this email already exists");
    }
}
