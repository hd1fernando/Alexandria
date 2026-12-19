using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Alexandria.IntegrationTest.Configurations;
using Alexandria.Models;

namespace Alexandria.IntegrationTest.Controllers;

public class PurchaseTest : IClassFixture<IntegrationTestFixture>
{
    private readonly HttpClient _client;

    public PurchaseTest(IntegrationTestFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidCpfAndCountryWithoutStates_ShouldReturnOkWithInitiatedPurchase()
    {
        var countryId = await CreateCountryAsync();
        var request = CreateValidRequest(countryId);
        request.Email = $"buyer-{Guid.NewGuid():N}@example.com";
        request.FirstName = "  Jane  ";
        request.LastName = "  Doe  ";
        request.Document = "529.982.247-25";
        request.Address = "  123 Main St  ";
        request.AddressComplement = "  Apt 4B  ";
        request.City = "  Springfield  ";
        request.PhoneNumber = "  +5511999999999  ";
        request.ZipCode = "  01001-000  ";

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Purchase partially generated successfully", body.Message);
        Assert.NotNull(body.Data);

        var purchase = body.Data!;
        Assert.Equal("Initiated", purchase.Status);
        Assert.Equal(request.Email, purchase.Email);
        Assert.Equal("Jane", purchase.FirstName);
        Assert.Equal("Doe", purchase.LastName);
        Assert.Equal("52998224725", purchase.Document);
        Assert.Equal("123 Main St", purchase.Address);
        Assert.Equal("Apt 4B", purchase.AddressComplement);
        Assert.Equal("Springfield", purchase.City);
        Assert.Equal(countryId, purchase.CountryId);
        Assert.Null(purchase.StateId);
        Assert.Equal("+5511999999999", purchase.PhoneNumber);
        Assert.Equal("01001-000", purchase.ZipCode);
    }

    [Theory]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    [InlineData("12.abc.345/01de-35", "12ABC34501DE35")]
    public async Task Create_WithValidCnpjAndCountryWithState_ShouldReturnOkWithInitiatedPurchase(
        string document,
        string expectedDocument)
    {
        var countryId = await CreateCountryAsync();
        var stateId = await CreateStateAsync(countryId);
        var request = CreateValidRequest(countryId, stateId);
        request.Document = document;

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);
        Assert.Equal("Initiated", body.Data!.Status);
        Assert.Equal(expectedDocument, body.Data.Document);
        Assert.Equal(countryId, body.Data.CountryId);
        Assert.Equal(stateId, body.Data.StateId);
    }

    [Theory]
    [InlineData("529.982.247-26")]
    [InlineData("111.111.111-11")]
    [InlineData("11.222.333/0001-80")]
    [InlineData("00.000.000/0000-00")]
    [InlineData("12.ABC.345/01DE-36")]
    [InlineData("123")]
    public async Task Create_WithInvalidDocument_ShouldReturnBadRequest(string document)
    {
        var countryId = await CreateCountryAsync();
        var request = CreateValidRequest(countryId);
        request.Document = document;

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);

        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Document", out var documentErrors));
        Assert.Equal("Document must be a valid CPF or CNPJ", documentErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithMissingRequiredFieldsOrInvalidEmail_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();

        CreatePurchaseRequest Invalid(Action<CreatePurchaseRequest> configure)
        {
            var request = CreateValidRequest(countryId);
            configure(request);
            return request;
        }

        var cases = new (CreatePurchaseRequest Request, string Field)[]
        {
            (Invalid(r => r.Email = null), "Email"),
            (Invalid(r => r.Email = "invalid-email"), "Email"),
            (Invalid(r => r.FirstName = null), "FirstName"),
            (Invalid(r => r.FirstName = "   "), "FirstName"),
            (Invalid(r => r.LastName = null), "LastName"),
            (Invalid(r => r.Document = null), "Document"),
            (Invalid(r => r.Address = null), "Address"),
            (Invalid(r => r.AddressComplement = null), "AddressComplement"),
            (Invalid(r => r.City = null), "City"),
            (Invalid(r => r.CountryId = null), "CountryId"),
            (Invalid(r => r.PhoneNumber = null), "PhoneNumber"),
            (Invalid(r => r.ZipCode = null), "ZipCode")
        };

        foreach (var (request, field) in cases)
        {
            var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();
            using var json = JsonDocument.Parse(content);

            Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
            Assert.True(errors.TryGetProperty(field, out _), $"Expected validation error for {field}");
        }
    }

    [Fact]
    public async Task Create_WithNonExistentCountry_ShouldReturnBadRequest()
    {
        var request = CreateValidRequest(999_999_999);

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);

        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CountryId", out var countryErrors));
        Assert.Equal("Country does not exist", countryErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithCountryThatHasStatesAndMissingState_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        await CreateStateAsync(countryId);
        var request = CreateValidRequest(countryId);
        request.StateId = null;

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);

        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("StateId", out var stateErrors));
        Assert.Equal("State is required when the selected country has states", stateErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithStateFromAnotherCountry_ShouldReturnBadRequest()
    {
        var firstCountryId = await CreateCountryAsync();
        var firstStateId = await CreateStateAsync(firstCountryId);
        var secondCountryId = await CreateCountryAsync();
        await CreateStateAsync(secondCountryId);
        var request = CreateValidRequest(secondCountryId, firstStateId);

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);

        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("StateId", out var stateErrors));
        Assert.Equal("State does not exist for the selected country", stateErrors[0].GetString());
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

    private async Task<long> CreateStateAsync(long countryId)
    {
        var response = await _client.PostAsJsonAsync("api/states", new CreateStateRequest
        {
            Name = $"State {Guid.NewGuid():N}",
            CountryId = countryId
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<StateResponse>>();
        Assert.NotNull(body);
        Assert.NotNull(body!.Data);

        return body.Data!.Id;
    }

    private static CreatePurchaseRequest CreateValidRequest(long countryId, long? stateId = null)
    {
        return new CreatePurchaseRequest
        {
            Email = $"buyer-{Guid.NewGuid():N}@example.com",
            FirstName = "Jane",
            LastName = "Doe",
            Document = "52998224725",
            Address = "123 Main St",
            AddressComplement = "Apt 4B",
            City = "Springfield",
            CountryId = countryId,
            StateId = stateId,
            PhoneNumber = "+5511999999999",
            ZipCode = "01001-000"
        };
    }
}
