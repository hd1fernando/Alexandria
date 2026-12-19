using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class AuthorRepository : IAuthorRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public AuthorRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Author> AddAsync(Author author, CancellationToken cancellationToken)
    {
        _dbContext.Set<Author>().Add(author);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return author;
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Author>().AnyAsync(a => a.Email == email, cancellationToken);
    }

    public Task<bool> ExistsByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Author>().AnyAsync(a => a.Id == id, cancellationToken);
    }
}
