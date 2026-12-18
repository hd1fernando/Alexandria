using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface IAuthorRepository
{
    Task<Author> AddAsync(Author author, CancellationToken cancellationToken);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken);
}
