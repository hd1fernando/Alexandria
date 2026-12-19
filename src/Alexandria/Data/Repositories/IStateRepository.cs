using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface IStateRepository
{
    Task<State> AddAsync(State state, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken);
    Task<bool> ExistsByCountryIdAsync(long countryId, CancellationToken cancellationToken);
    Task<bool> ExistsByIdAndCountryIdAsync(long id, long countryId, CancellationToken cancellationToken);
}
