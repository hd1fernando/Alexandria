using Alexandria.Models;

namespace Alexandria.Services.Books;

public interface IBookService
{
    Task<BookResponse> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookListItemResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<BookResponse?> GetByIdAsync(long id, CancellationToken cancellationToken);
}
