using Alexandria.Models;
using Alexandria.Services.Purchases;
using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

[ApiController]
[Route("api/purchases")]
public class PurchaseController : ControllerBase
{
    private readonly IPurchaseService _purchaseService;

    public PurchaseController(IPurchaseService purchaseService)
    {
        _purchaseService = purchaseService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] FinalizePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var purchase = await _purchaseService.CreateAsync(request, cancellationToken);

        return Created($"/api/purchases/{purchase.Id}", new ApiResponse<PurchaseCreatedResponse>
        {
            Success = true,
            Data = purchase,
            Message = "Purchase created successfully"
        });
    }

    [HttpPost("preview")]
    public async Task<IActionResult> PreviewAsync(
        [FromBody] CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var purchase = await _purchaseService.PreviewAsync(request, cancellationToken);

        return Ok(new ApiResponse<PurchaseResponse>
        {
            Success = true,
            Data = purchase,
            Message = "Purchase partially generated successfully"
        });
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        var purchase = await _purchaseService.GetByIdAsync(id, cancellationToken);

        if (purchase is null)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = "Purchase not found"
            });
        }

        return Ok(new ApiResponse<PurchaseCreatedResponse>
        {
            Success = true,
            Data = purchase,
            Message = "Purchase retrieved successfully"
        });
    }
}
