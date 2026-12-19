using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface IBookRepository
{
    Task<Book> AddAsync(Book book, CancellationToken cancellationToken);
    Task<bool> ExistsByTitleAsync(string title, CancellationToken cancellationToken);
    Task<bool> ExistsByIsbnAsync(string isbn, CancellationToken cancellationToken);
    Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken cancellationToken);
    Task<Book?> GetByIdAsync(long id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Book>> GetByIdsAsync(IEnumerable<long> ids, CancellationToken cancellationToken);
}
