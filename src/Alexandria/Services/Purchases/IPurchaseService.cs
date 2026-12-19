using Alexandria.Models;

namespace Alexandria.Services.Purchases;

public interface IPurchaseService
{
    Task<PurchaseResponse> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken);
}
