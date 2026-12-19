using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class CountryRepository : ICountryRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public CountryRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Country> AddAsync(Country country, CancellationToken cancellationToken)
    {
        _dbContext.Set<Country>().Add(country);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return country;
    }

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Country>().AnyAsync(c => c.Name == name, cancellationToken);
    }

    public Task<bool> ExistsByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Country>().AnyAsync(c => c.Id == id, cancellationToken);
    }
}
