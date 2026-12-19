using Alexandria.Models;

namespace Alexandria.Services.States;

public interface IStateService
{
    Task<StateResponse> CreateAsync(CreateStateRequest request, CancellationToken cancellationToken);
}
