using Alexandria.Models;

namespace Alexandria.Services.Purchases;

public interface IPurchaseService
{
    Task<PurchaseResponse> PreviewAsync(CreatePurchaseRequest request, CancellationToken cancellationToken);
    Task<PurchaseCreatedResponse> CreateAsync(FinalizePurchaseRequest request, CancellationToken cancellationToken);
    Task<PurchaseCreatedResponse?> GetByIdAsync(long id, CancellationToken cancellationToken);
}
