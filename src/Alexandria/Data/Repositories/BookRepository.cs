using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class BookRepository : IBookRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public BookRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Book> AddAsync(Book book, CancellationToken cancellationToken)
    {
        _dbContext.Set<Book>().Add(book);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return book;
    }

    public Task<bool> ExistsByTitleAsync(string title, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Book>().AnyAsync(b => b.Title == title, cancellationToken);
    }

    public Task<bool> ExistsByIsbnAsync(string isbn, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Book>().AnyAsync(b => b.Isbn == isbn, cancellationToken);
    }

    public async Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Set<Book>()
            .AsNoTracking()
            .OrderBy(b => b.Title)
            .ToListAsync(cancellationToken);
    }

    public Task<Book?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Book>()
            .AsNoTracking()
            .SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Book>> GetByIdsAsync(
        IEnumerable<long> ids,
        CancellationToken cancellationToken)
    {
        var bookIds = ids.Distinct().ToList();

        return await _dbContext.Set<Book>()
            .AsNoTracking()
            .Where(b => bookIds.Contains(b.Id))
            .ToListAsync(cancellationToken);
    }
}
