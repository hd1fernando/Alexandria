using Alexandria.Models;

namespace Alexandria.Services.Coupons;

public interface ICouponService
{
    Task<CouponResponse> CreateAsync(CreateCouponRequest request, CancellationToken cancellationToken);
}
