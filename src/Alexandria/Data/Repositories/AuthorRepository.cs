using Alexandria.Data.Entities;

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
}
