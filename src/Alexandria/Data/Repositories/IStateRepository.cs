using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface IStateRepository
{
    Task<State> AddAsync(State state, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken);
}
