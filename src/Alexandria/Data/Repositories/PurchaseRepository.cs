using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class PurchaseRepository : IPurchaseRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public PurchaseRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Purchase> AddAsync(Purchase purchase, CancellationToken cancellationToken)
    {
        _dbContext.Set<Purchase>().Add(purchase);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return purchase;
    }

    public Task<Purchase?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Purchase>()
            .AsNoTracking()
            .Include(p => p.Items)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
