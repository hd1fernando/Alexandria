using Alexandria.Data.Entities;

namespace Alexandria.Data.Repositories;

public interface ICouponRepository
{
    Task<Coupon> AddAsync(Coupon coupon, CancellationToken cancellationToken);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken);
    Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken);
}
