using Alexandria.Models;
using Alexandria.Services.States;
using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

[ApiController]
[Route("api/states")]
public class StateController : ControllerBase
{
    private readonly IStateService _stateService;

    public StateController(IStateService stateService)
    {
        _stateService = stateService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateStateRequest request,
        CancellationToken cancellationToken)
    {
        var state = await _stateService.CreateAsync(request, cancellationToken);

        return Ok(new ApiResponse<StateResponse>
        {
            Success = true,
            Data = state,
            Message = "State created successfully"
        });
    }
}
