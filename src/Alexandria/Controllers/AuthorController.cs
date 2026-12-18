using Alexandria.Models;
using Alexandria.Services.Authors;
using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

[ApiController]
[Route("api/authors")]
public class AuthorController : ControllerBase
{
    private readonly IAuthorService _authorService;

    public AuthorController(IAuthorService authorService)
    {
        _authorService = authorService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateAuthorRequest request,
        CancellationToken cancellationToken)
    {
        var author = await _authorService.CreateAsync(request, cancellationToken);

        return Ok(new ApiResponse<AuthorResponse>
        {
            Success = true,
            Data = author,
            Message = "Author created successfully"
        });
    }
}
