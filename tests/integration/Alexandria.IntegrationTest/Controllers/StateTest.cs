using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Alexandria.Data;
using Alexandria.Data.Entities;
using Alexandria.IntegrationTest.Configurations;
using Alexandria.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Alexandria.IntegrationTest.Controllers;

public class StateTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public StateTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidData_ShouldReturnOkAndPersistState()
    {
        var countryId = await CreateCountryAsync();
        var name = $"State {Guid.NewGuid():N}";
        var request = new CreateStateRequest
        {
            Name = name,
            CountryId = countryId
        };

        var response = await _client.PostAsJsonAsync("api/states", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<StateResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("State created successfully", body.Message);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.Id > 0);
        Assert.Equal(name, body.Data.Name);
        Assert.Equal(countryId, body.Data.CountryId);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<State>().SingleOrDefaultAsync(s => s.Id == body.Data.Id);

        Assert.NotNull(persisted);
        Assert.Equal(name, persisted!.Name);
        Assert.Equal(countryId, persisted.CountryId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithMissingName_ShouldReturnBadRequest(string? name)
    {
        var request = new CreateStateRequest
        {
            Name = name,
            CountryId = 1
        };

        var response = await _client.PostAsJsonAsync("api/states", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task Create_WithMissingCountry_ShouldReturnBadRequest()
    {
        var request = new CreateStateRequest
        {
            Name = $"State {Guid.NewGuid():N}",
            CountryId = null
        };

        var response = await _client.PostAsJsonAsync("api/states", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CountryId", out _));
    }

    [Fact]
    public async Task Create_WithNonExistentCountry_ShouldReturnBadRequest()
    {
        var request = new CreateStateRequest
        {
            Name = $"State {Guid.NewGuid():N}",
            CountryId = 999_999_999
        };

        var response = await _client.PostAsJsonAsync("api/states", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CountryId", out var countryErrors));
        Assert.Equal("Country does not exist", countryErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithDuplicateName_ShouldReturnBadRequestAndPersistOnlyOneState()
    {
        var firstCountryId = await CreateCountryAsync();
        var secondCountryId = await CreateCountryAsync();
        var name = $"Duplicate {Guid.NewGuid():N}";

        var firstResponse = await _client.PostAsJsonAsync("api/states", new CreateStateRequest
        {
            Name = name,
            CountryId = firstCountryId
        });
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var response = await _client.PostAsJsonAsync("api/states", new CreateStateRequest
        {
            Name = name,
            CountryId = secondCountryId
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out var nameErrors));
        Assert.Equal("A state with this name already exists", nameErrors[0].GetString());

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var statesWithName = await dbContext.Set<State>().Where(s => s.Name == name).ToListAsync();

        Assert.Single(statesWithName);
    }

    [Fact]
    public async Task Create_WithDuplicateNameAfterTrimming_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        var name = $"Trimmed {Guid.NewGuid():N}";

        var firstResponse = await _client.PostAsJsonAsync("api/states", new CreateStateRequest
        {
            Name = name,
            CountryId = countryId
        });
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var response = await _client.PostAsJsonAsync("api/states", new CreateStateRequest
        {
            Name = $"  {name}  ",
            CountryId = countryId
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out _));
    }

    private async Task<long> CreateCountryAsync()
    {
        var response = await _client.PostAsJsonAsync("api/countries", new CreateCountryRequest
        {
            Name = $"Country {Guid.NewGuid():N}"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<CountryResponse>>();
        Assert.NotNull(body);
        Assert.NotNull(body!.Data);

        return body.Data!.Id;
    }
}
