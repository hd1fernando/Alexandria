using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Alexandria.Services.Countries;

public class CountryService : ICountryService
{
    private readonly ICountryRepository _countryRepository;

    public CountryService(ICountryRepository countryRepository)
    {
        _countryRepository = countryRepository;
    }

    public async Task<CountryResponse> CreateAsync(CreateCountryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name!.Trim();

        if (await _countryRepository.ExistsByNameAsync(name, cancellationToken))
        {
            throw CreateDuplicateNameException();
        }

        var country = new Country
        {
            Name = name
        };

        try
        {
            await _countryRepository.AddAsync(country, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_Countries_Name"
        })
        {
            throw CreateDuplicateNameException();
        }

        return new CountryResponse
        {
            Id = country.Id,
            Name = country.Name
        };
    }

    private static ValidationException CreateDuplicateNameException()
    {
        return new ValidationException("Name", "A country with this name already exists");
    }
}
