using Alexandria.Models;
using Alexandria.Services.Countries;
using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

[ApiController]
[Route("api/countries")]
public class CountryController : ControllerBase
{
    private readonly ICountryService _countryService;

    public CountryController(ICountryService countryService)
    {
        _countryService = countryService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateCountryRequest request,
        CancellationToken cancellationToken)
    {
        var country = await _countryService.CreateAsync(request, cancellationToken);

        return Ok(new ApiResponse<CountryResponse>
        {
            Success = true,
            Data = country,
            Message = "Country created successfully"
        });
    }
}
