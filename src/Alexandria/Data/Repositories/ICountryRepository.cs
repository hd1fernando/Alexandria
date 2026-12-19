using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface ICountryRepository
{
    Task<Country> AddAsync(Country country, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken);
    Task<bool> ExistsByIdAsync(long id, CancellationToken cancellationToken);
}
