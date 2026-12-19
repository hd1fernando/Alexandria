using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface IPurchaseRepository
{
    Task<Purchase> AddAsync(Purchase purchase, CancellationToken cancellationToken);
}
