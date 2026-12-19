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

public class CouponTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public CouponTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidData_ShouldReturnOkAndPersistCoupon()
    {
        var code = $"Coupon-{Guid.NewGuid():N}";
        var expirationDate = FutureDate();
        var request = new CreateCouponRequest
        {
            Code = $"  {code}  ",
            DiscountPercentage = 15.5m,
            ExpirationDate = expirationDate
        };

        var response = await _client.PostAsJsonAsync("api/coupons", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<CouponResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Coupon created successfully", body.Message);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.Id > 0);
        Assert.Equal(code, body.Data.Code);
        Assert.Equal(15.5m, body.Data.DiscountPercentage);
        Assert.Equal(expirationDate, body.Data.ExpirationDate);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Coupon>().SingleOrDefaultAsync(c => c.Id == body.Data.Id);

        Assert.NotNull(persisted);
        Assert.Equal(code, persisted!.Code);
        Assert.Equal(15.5m, persisted.DiscountPercentage);
        Assert.Equal(expirationDate, persisted.ExpirationDate);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithMissingCode_ShouldReturnBadRequest(string? code)
    {
        var request = CreateValidRequest();
        request.Code = code;

        var response = await _client.PostAsJsonAsync("api/coupons", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Code", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0d)]
    [InlineData(-10d)]
    public async Task Create_WithInvalidDiscountPercentage_ShouldReturnBadRequest(double? discountPercentage)
    {
        var request = CreateValidRequest();
        request.DiscountPercentage = discountPercentage.HasValue
            ? (decimal)discountPercentage.Value
            : null;

        var response = await _client.PostAsJsonAsync("api/coupons", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("DiscountPercentage", out _));
    }

    [Fact]
    public async Task Create_WithMissingExpirationDate_ShouldReturnBadRequest()
    {
        var request = CreateValidRequest();
        request.ExpirationDate = null;

        var response = await _client.PostAsJsonAsync("api/coupons", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("ExpirationDate", out _));
    }

    [Fact]
    public async Task Create_WithPastExpirationDate_ShouldReturnBadRequest()
    {
        var request = CreateValidRequest();
        request.ExpirationDate = DateTimeOffset.UtcNow.AddDays(-1);

        var response = await _client.PostAsJsonAsync("api/coupons", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("ExpirationDate", out var expirationDateErrors));
        Assert.Equal("Expiration date must be in the future", expirationDateErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithDuplicateCode_ShouldReturnBadRequestAndPersistOnlyOneCoupon()
    {
        var code = $"Duplicate Coupon {Guid.NewGuid():N}";
        var firstRequest = CreateValidRequest();
        firstRequest.Code = code;

        var firstResponse = await _client.PostAsJsonAsync("api/coupons", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = CreateValidRequest();
        duplicateRequest.Code = $"  {code}  ";

        var response = await _client.PostAsJsonAsync("api/coupons", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Code", out var codeErrors));
        Assert.Equal("A coupon with this code already exists", codeErrors[0].GetString());

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var couponsWithCode = await dbContext.Set<Coupon>().Where(c => c.Code == code).ToListAsync();

        Assert.Single(couponsWithCode);
    }

    private static CreateCouponRequest CreateValidRequest()
    {
        return new CreateCouponRequest
        {
            Code = $"Coupon-{Guid.NewGuid():N}",
            DiscountPercentage = 10m,
            ExpirationDate = FutureDate()
        };
    }

    private static DateTimeOffset FutureDate()
    {
        return new DateTimeOffset(DateTimeOffset.UtcNow.AddDays(30).Date, TimeSpan.Zero);
    }
}
