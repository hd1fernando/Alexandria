using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class StateRepository : IStateRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public StateRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<State> AddAsync(State state, CancellationToken cancellationToken)
    {
        _dbContext.Set<State>().Add(state);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return state;
    }

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken)
    {
        return _dbContext.Set<State>().AnyAsync(s => s.Name == name, cancellationToken);
    }

    public Task<bool> ExistsByCountryIdAsync(long countryId, CancellationToken cancellationToken)
    {
        return _dbContext.Set<State>().AnyAsync(s => s.CountryId == countryId, cancellationToken);
    }

    public Task<bool> ExistsByIdAndCountryIdAsync(long id, long countryId, CancellationToken cancellationToken)
    {
        return _dbContext.Set<State>().AnyAsync(s => s.Id == id && s.CountryId == countryId, cancellationToken);
    }
}
