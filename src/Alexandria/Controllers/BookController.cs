using Alexandria.Models;
using Alexandria.Services.Books;
using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

[ApiController]
[Route("api/books")]
public class BookController : ControllerBase
{
    private readonly IBookService _bookService;

    public BookController(IBookService bookService)
    {
        _bookService = bookService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllAsync(CancellationToken cancellationToken)
    {
        var books = await _bookService.GetAllAsync(cancellationToken);

        return Ok(new ApiResponse<IReadOnlyList<BookListItemResponse>>
        {
            Success = true,
            Data = books,
            Message = "Books retrieved successfully"
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var book = await _bookService.CreateAsync(request, cancellationToken);

        return Ok(new ApiResponse<BookResponse>
        {
            Success = true,
            Data = book,
            Message = "Book created successfully"
        });
    }
}
