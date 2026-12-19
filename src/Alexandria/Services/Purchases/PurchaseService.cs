using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;

namespace Alexandria.Services.Purchases;

public class PurchaseService : IPurchaseService
{
    private readonly ICountryRepository _countryRepository;
    private readonly IStateRepository _stateRepository;

    public PurchaseService(
        ICountryRepository countryRepository,
        IStateRepository stateRepository)
    {
        _countryRepository = countryRepository;
        _stateRepository = stateRepository;
    }

    public async Task<PurchaseResponse> CreateAsync(
        CreatePurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!DocumentValidator.TryNormalize(request.Document, out var document))
        {
            errors["Document"] = ["Document must be a valid CPF or CNPJ"];
        }

        var countryId = request.CountryId!.Value;

        if (!await _countryRepository.ExistsByIdAsync(countryId, cancellationToken))
        {
            errors["CountryId"] = ["Country does not exist"];
        }
        else if (request.StateId.HasValue)
        {
            if (!await _stateRepository.ExistsByIdAndCountryIdAsync(
                    request.StateId.Value,
                    countryId,
                    cancellationToken))
            {
                errors["StateId"] = ["State does not exist for the selected country"];
            }
        }
        else if (await _stateRepository.ExistsByCountryIdAsync(countryId, cancellationToken))
        {
            errors["StateId"] = ["State is required when the selected country has states"];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        return new PurchaseResponse
        {
            Status = "Initiated",
            Email = request.Email!.Trim(),
            FirstName = request.FirstName!.Trim(),
            LastName = request.LastName!.Trim(),
            Document = document,
            Address = request.Address!.Trim(),
            AddressComplement = request.AddressComplement!.Trim(),
            City = request.City!.Trim(),
            CountryId = countryId,
            StateId = request.StateId,
            PhoneNumber = request.PhoneNumber!.Trim(),
            ZipCode = request.ZipCode!.Trim()
        };
    }
}
