using Alexandria.Models;
using Alexandria.Services.Coupons;
using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

[ApiController]
[Route("api/coupons")]
public class CouponController : ControllerBase
{
    private readonly ICouponService _couponService;

    public CouponController(ICouponService couponService)
    {
        _couponService = couponService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateCouponRequest request,
        CancellationToken cancellationToken)
    {
        var coupon = await _couponService.CreateAsync(request, cancellationToken);

        return Ok(new ApiResponse<CouponResponse>
        {
            Success = true,
            Data = coupon,
            Message = "Coupon created successfully"
        });
    }
}
