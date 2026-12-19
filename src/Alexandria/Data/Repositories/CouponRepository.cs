using Alexandria.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Alexandria.Data.Repositories;

public class CouponRepository : ICouponRepository
{
    private readonly AlexandriaDbContext _dbContext;

    public CouponRepository(AlexandriaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Coupon> AddAsync(Coupon coupon, CancellationToken cancellationToken)
    {
        _dbContext.Set<Coupon>().Add(coupon);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return coupon;
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Coupon>().AnyAsync(c => c.Code == code, cancellationToken);
    }

    public Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken)
    {
        return _dbContext.Set<Coupon>()
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Code == code, cancellationToken);
    }
}
