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

public class CountryTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public CountryTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidData_ShouldReturnOkAndPersistCountry()
    {
        var name = $"Country {Guid.NewGuid():N}";
        var request = new CreateCountryRequest
        {
            Name = name
        };

        var response = await _client.PostAsJsonAsync("api/countries", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<CountryResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Country created successfully", body.Message);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.Id > 0);
        Assert.Equal(name, body.Data.Name);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Country>().SingleOrDefaultAsync(c => c.Id == body.Data.Id);

        Assert.NotNull(persisted);
        Assert.Equal(name, persisted!.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithMissingName_ShouldReturnBadRequest(string? name)
    {
        var request = new CreateCountryRequest
        {
            Name = name
        };

        var response = await _client.PostAsJsonAsync("api/countries", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task Create_WithDuplicateName_ShouldReturnBadRequestAndPersistOnlyOneCountry()
    {
        var name = $"Duplicate {Guid.NewGuid():N}";
        var firstRequest = new CreateCountryRequest
        {
            Name = name
        };

        var firstResponse = await _client.PostAsJsonAsync("api/countries", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = new CreateCountryRequest
        {
            Name = name
        };

        var response = await _client.PostAsJsonAsync("api/countries", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out var nameErrors));
        Assert.Equal("A country with this name already exists", nameErrors[0].GetString());

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var countriesWithName = await dbContext.Set<Country>().Where(c => c.Name == name).ToListAsync();

        Assert.Single(countriesWithName);
    }

    [Fact]
    public async Task Create_WithDuplicateNameAfterTrimming_ShouldReturnBadRequest()
    {
        var name = $"Trimmed {Guid.NewGuid():N}";
        var firstRequest = new CreateCountryRequest
        {
            Name = name
        };

        var firstResponse = await _client.PostAsJsonAsync("api/countries", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = new CreateCountryRequest
        {
            Name = $"  {name}  "
        };

        var response = await _client.PostAsJsonAsync("api/countries", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out _));
    }
}
