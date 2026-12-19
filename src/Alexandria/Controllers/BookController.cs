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

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        var book = await _bookService.GetByIdAsync(id, cancellationToken);

        if (book is null)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Message = "Book not found"
            });
        }

        return Ok(new ApiResponse<BookResponse>
        {
            Success = true,
            Data = book,
            Message = "Book retrieved successfully"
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
