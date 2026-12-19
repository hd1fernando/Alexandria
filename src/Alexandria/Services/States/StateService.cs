using Alexandria.Data.Entities;
using Alexandria.Data.Repositories;
using Alexandria.Exceptions;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Alexandria.Services.States;

public class StateService : IStateService
{
    private readonly IStateRepository _stateRepository;
    private readonly ICountryRepository _countryRepository;

    public StateService(
        IStateRepository stateRepository,
        ICountryRepository countryRepository)
    {
        _stateRepository = stateRepository;
        _countryRepository = countryRepository;
    }

    public async Task<StateResponse> CreateAsync(CreateStateRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name!.Trim();
        var errors = new Dictionary<string, string[]>();

        if (await _stateRepository.ExistsByNameAsync(name, cancellationToken))
        {
            errors["Name"] = ["A state with this name already exists"];
        }

        if (!await _countryRepository.ExistsByIdAsync(request.CountryId!.Value, cancellationToken))
        {
            errors["CountryId"] = ["Country does not exist"];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var state = new State
        {
            Name = name,
            CountryId = request.CountryId.Value
        };

        try
        {
            await _stateRepository.AddAsync(state, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_States_Name"
        })
        {
            throw new ValidationException("Name", "A state with this name already exists");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ForeignKeyViolation,
            ConstraintName: "FK_States_Countries"
        })
        {
            throw new ValidationException("CountryId", "Country does not exist");
        }

        return new StateResponse
        {
            Id = state.Id,
            Name = state.Name,
            CountryId = state.CountryId
        };
    }
}
