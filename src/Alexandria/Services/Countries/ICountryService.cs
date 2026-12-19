using Alexandria.Models;

namespace Alexandria.Services.Countries;

public interface ICountryService
{
    Task<CountryResponse> CreateAsync(CreateCountryRequest request, CancellationToken cancellationToken);
}
