using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Alexandria.Services.Coupons;

public class CouponService : ICouponService
{
    private readonly ICouponRepository _couponRepository;

    public CouponService(ICouponRepository couponRepository)
    {
        _couponRepository = couponRepository;
    }

    public async Task<CouponResponse> CreateAsync(CreateCouponRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code!.Trim();
        var errors = new Dictionary<string, string[]>();

        if (request.DiscountPercentage!.Value <= 0)
        {
            errors["DiscountPercentage"] = ["Discount percentage must be greater than zero"];
        }

        if (request.ExpirationDate!.Value <= DateTimeOffset.UtcNow)
        {
            errors["ExpirationDate"] = ["Expiration date must be in the future"];
        }

        if (await _couponRepository.ExistsByCodeAsync(code, cancellationToken))
        {
            errors["Code"] = ["A coupon with this code already exists"];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var coupon = new Coupon
        {
            Code = code,
            DiscountPercentage = request.DiscountPercentage.Value,
            ExpirationDate = request.ExpirationDate.Value
        };

        try
        {
            await _couponRepository.AddAsync(coupon, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_Coupons_Code"
        })
        {
            throw new ValidationException("Code", "A coupon with this code already exists");
        }

        return new CouponResponse
        {
            Id = coupon.Id,
            Code = coupon.Code,
            DiscountPercentage = coupon.DiscountPercentage,
            ExpirationDate = coupon.ExpirationDate
        };
    }
}
