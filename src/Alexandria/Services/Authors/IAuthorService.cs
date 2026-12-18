using Alexandria.Models;

namespace Alexandria.Services.Authors;

public interface IAuthorService
{
    Task<AuthorResponse> CreateAsync(CreateAuthorRequest request, CancellationToken cancellationToken);
}
