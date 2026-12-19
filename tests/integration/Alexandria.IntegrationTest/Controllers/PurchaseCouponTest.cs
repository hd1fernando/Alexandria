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

public class PurchaseCouponTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public PurchaseCouponTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Preview_WithValidCoupon_ShouldReturnOkWithCouponApplied()
    {
        var countryId = await CreateCountryAsync();
        var code = $"Preview Coupon {Guid.NewGuid():N}";
        var expirationDate = FutureDate();
        var coupon = await CreateCouponAsync(code, 15m, expirationDate);
        var request = CreateValidPreviewRequest(countryId);
        request.CouponCode = $"  {code}  ";

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Purchase partially generated successfully", body.Message);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.CouponApplied);
        Assert.NotNull(body.Data.Coupon);
        Assert.Equal(coupon.Id, body.Data.Coupon!.Id);
        Assert.Equal(code, body.Data.Coupon.Code);
        Assert.Equal(15m, body.Data.Coupon.DiscountPercentage);
        Assert.Equal(expirationDate, body.Data.Coupon.ExpirationDate);
    }

    [Fact]
    public async Task Preview_WithInvalidCouponCode_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        var request = CreateValidPreviewRequest(countryId);
        request.CouponCode = $"Missing-{Guid.NewGuid():N}";

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CouponCode", out var couponCodeErrors));
        Assert.Equal("Coupon does not exist", couponCodeErrors[0].GetString());
    }

    [Fact]
    public async Task Preview_WithExpiredCoupon_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        var code = $"Expired Preview {Guid.NewGuid():N}";
        await CreateCouponAsync(code, 10m, DateTimeOffset.UtcNow.AddDays(-1));
        var request = CreateValidPreviewRequest(countryId);
        request.CouponCode = code;

        var response = await _client.PostAsJsonAsync("api/purchases/preview", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CouponCode", out var couponCodeErrors));
        Assert.Equal("Coupon has expired", couponCodeErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithValidCoupon_ShouldReturnCreatedWithDiscountedTotalAndImmutableSnapshot()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var code = $"Final Coupon {Guid.NewGuid():N}";
        var expirationDate = FutureDate();
        var coupon = await CreateCouponAsync(code, 15m, expirationDate);
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 2,
            total: 40m,
            couponCode: $"  {code}  ");

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseCreatedResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);

        var purchase = body.Data!;
        Assert.EndsWith($"/api/purchases/{purchase.Id}", response.Headers.Location!.ToString());
        Assert.Equal(40m, purchase.Total);
        Assert.True(purchase.CouponApplied);
        Assert.Equal(34m, purchase.FinalTotal);
        Assert.NotNull(purchase.Coupon);
        Assert.Equal(coupon.Id, purchase.Coupon!.Id);
        Assert.Equal(code, purchase.Coupon.Code);
        Assert.Equal(15m, purchase.Coupon.DiscountPercentage);
        Assert.Equal(expirationDate, purchase.Coupon.ExpirationDate);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Purchase>().SingleAsync(p => p.Id == purchase.Id);

        Assert.Equal(40m, persisted.Total);
        Assert.Equal(coupon.Id, persisted.CouponId);
        Assert.Equal(code, persisted.CouponCode);
        Assert.Equal(15m, persisted.CouponDiscountPercentage);
        Assert.Equal(expirationDate, persisted.CouponExpirationDate);
        Assert.Equal(34m, persisted.FinalTotal);

        var couponEntity = await dbContext.Set<Coupon>().SingleAsync(c => c.Id == coupon.Id);
        couponEntity.Code = $"Changed-{Guid.NewGuid():N}";
        couponEntity.DiscountPercentage = 50m;
        couponEntity.ExpirationDate = FutureDate().AddDays(1);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var persistedAfterCouponChange = await dbContext.Set<Purchase>().SingleAsync(p => p.Id == purchase.Id);

        Assert.Equal(code, persistedAfterCouponChange.CouponCode);
        Assert.Equal(15m, persistedAfterCouponChange.CouponDiscountPercentage);
        Assert.Equal(expirationDate, persistedAfterCouponChange.CouponExpirationDate);
        Assert.Equal(34m, persistedAfterCouponChange.FinalTotal);
    }

    [Fact]
    public async Task Create_WithValidCouponAndDiscountedCartTotal_ShouldPersistOriginalAndFinalTotals()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var code = $"Discounted Cart Coupon {Guid.NewGuid():N}";
        await CreateCouponAsync(code, 10m, FutureDate());
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 1,
            total: 18m,
            couponCode: code);

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseCreatedResponse>>();
        Assert.NotNull(body);
        Assert.NotNull(body!.Data);
        Assert.Equal(20m, body.Data!.Total);
        Assert.True(body.Data.CouponApplied);
        Assert.Equal(18m, body.Data.FinalTotal);
    }

    [Fact]
    public async Task Create_WithInvalidCouponCode_ShouldReturnBadRequestAndNotPersist()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 1,
            total: 20m,
            couponCode: $"Missing-{Guid.NewGuid():N}");
        var purchaseCountBefore = await CountPurchasesAsync();

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CouponCode", out var couponCodeErrors));
        Assert.Equal("Coupon does not exist", couponCodeErrors[0].GetString());
        Assert.Equal(purchaseCountBefore, await CountPurchasesAsync());
    }

    [Fact]
    public async Task Create_WithExpiredCoupon_ShouldReturnBadRequestAndNotPersist()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var code = $"Expired Final {Guid.NewGuid():N}";
        await CreateCouponAsync(code, 10m, DateTimeOffset.UtcNow.AddDays(-1));
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 1,
            total: 20m,
            couponCode: code);
        var purchaseCountBefore = await CountPurchasesAsync();

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CouponCode", out var couponCodeErrors));
        Assert.Equal("Coupon has expired", couponCodeErrors[0].GetString());
        Assert.Equal(purchaseCountBefore, await CountPurchasesAsync());
    }

    [Fact]
    public async Task Create_WithoutCoupon_ShouldReturnCreatedWithoutCouponAndNullFinalTotal()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 1,
            total: 20m);

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseCreatedResponse>>();
        Assert.NotNull(body);
        Assert.NotNull(body!.Data);
        Assert.Equal(20m, body.Data!.Total);
        Assert.False(body.Data.CouponApplied);
        Assert.Null(body.Data.FinalTotal);
        Assert.Null(body.Data.Coupon);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Purchase>().SingleAsync(p => p.Id == body.Data.Id);

        Assert.Null(persisted.CouponId);
        Assert.Null(persisted.CouponCode);
        Assert.Null(persisted.CouponDiscountPercentage);
        Assert.Null(persisted.CouponExpirationDate);
        Assert.Null(persisted.FinalTotal);
    }

    [Fact]
    public async Task GetById_WithPurchaseWithoutCoupon_ShouldReturnOkWithNullCouponFields()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 1,
            total: 20m);
        var created = await CreatePurchaseAsync(request);

        var response = await _client.GetAsync($"api/purchases/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal("Purchase retrieved successfully", root.GetProperty("message").GetString());

        var data = root.GetProperty("data");
        Assert.Equal(created.Id, data.GetProperty("id").GetInt64());
        Assert.Equal("Initiated", data.GetProperty("status").GetString());
        Assert.Equal(20m, data.GetProperty("total").GetDecimal());
        Assert.True(data.TryGetProperty("couponApplied", out var couponApplied));
        Assert.False(couponApplied.GetBoolean());
        Assert.True(data.TryGetProperty("finalTotal", out var finalTotal));
        Assert.Equal(JsonValueKind.Null, finalTotal.ValueKind);
        Assert.True(data.TryGetProperty("coupon", out var coupon));
        Assert.Equal(JsonValueKind.Null, coupon.ValueKind);

        var items = data.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(book.Id, items[0].GetProperty("bookId").GetInt64());
        Assert.Equal(1, items[0].GetProperty("quantity").GetInt32());
        Assert.Equal(20m, items[0].GetProperty("unitPrice").GetDecimal());
    }

    [Fact]
    public async Task GetById_WithPurchaseWithCoupon_ShouldReturnOriginalAndFinalTotals()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var code = $"Details Coupon {Guid.NewGuid():N}";
        var expirationDate = FutureDate();
        var coupon = await CreateCouponAsync(code, 10m, expirationDate);
        var request = CreateValidFinalRequest(
            countryId,
            book.Id,
            quantity: 2,
            total: 40m,
            couponCode: code);
        var created = await CreatePurchaseAsync(request);

        var response = await _client.GetAsync($"api/purchases/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseCreatedResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Purchase retrieved successfully", body.Message);
        Assert.NotNull(body.Data);

        var purchase = body.Data!;
        Assert.Equal(created.Id, purchase.Id);
        Assert.Equal("Initiated", purchase.Status);
        Assert.Equal(40m, purchase.Total);
        Assert.True(purchase.CouponApplied);
        Assert.Equal(36m, purchase.FinalTotal);
        Assert.NotNull(purchase.Coupon);
        Assert.Equal(coupon.Id, purchase.Coupon!.Id);
        Assert.Equal(code, purchase.Coupon.Code);
        Assert.Equal(10m, purchase.Coupon.DiscountPercentage);
        Assert.Equal(expirationDate, purchase.Coupon.ExpirationDate);
        Assert.Single(purchase.Items);
        Assert.Equal(book.Id, purchase.Items[0].BookId);
        Assert.Equal(2, purchase.Items[0].Quantity);
        Assert.Equal(20m, purchase.Items[0].UnitPrice);
    }

    [Fact]
    public async Task GetById_WithUnknownId_ShouldReturnNotFound()
    {
        var response = await _client.GetAsync("api/purchases/999999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(body);
        Assert.False(body!.Success);
        Assert.Equal("Purchase not found", body.Message);
        Assert.Null(body.Data);
    }

    private async Task<PurchaseCreatedResponse> CreatePurchaseAsync(FinalizePurchaseRequest request)
    {
        var response = await _client.PostAsJsonAsync("api/purchases", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseCreatedResponse>>();
        Assert.NotNull(body);
        Assert.NotNull(body!.Data);

        return body.Data!;
    }

    private async Task<long> CreateCountryAsync()
    {
        var response = await _client.PostAsJsonAsync("api/countries", new CreateCountryRequest
        {
            Name = $"Coupon Purchase Country {Guid.NewGuid():N}"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<CountryResponse>>();
        Assert.NotNull(body);
        Assert.NotNull(body!.Data);

        return body.Data!.Id;
    }

    private async Task<Coupon> CreateCouponAsync(string code, decimal discountPercentage, DateTimeOffset expirationDate)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var coupon = new Coupon
        {
            Code = code,
            DiscountPercentage = discountPercentage,
            ExpirationDate = expirationDate
        };

        dbContext.Set<Coupon>().Add(coupon);
        await dbContext.SaveChangesAsync();
        return coupon;
    }

    private async Task<Book> CreateBookAsync(decimal price)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();

        var author = new Author
        {
            Name = $"Coupon Author {Guid.NewGuid():N}",
            Email = $"coupon-author-{Guid.NewGuid():N}@example.com",
            Description = "Coupon purchase test author",
            RegisteredAt = DateTimeOffset.UtcNow
        };
        var category = new Category
        {
            Name = $"Coupon Category {Guid.NewGuid():N}"
        };

        dbContext.Set<Author>().Add(author);
        dbContext.Set<Category>().Add(category);
        await dbContext.SaveChangesAsync();

        var book = new Book
        {
            Title = $"Coupon Book {Guid.NewGuid():N}",
            Summary = "Coupon purchase test book",
            TableOfContents = "# Contents",
            Price = price,
            Pages = 100,
            Isbn = $"coupon-isbn-{Guid.NewGuid():N}",
            PublicationDate = FutureDate(),
            CategoryId = category.Id,
            AuthorId = author.Id
        };

        dbContext.Set<Book>().Add(book);
        await dbContext.SaveChangesAsync();

        return book;
    }

    private async Task<int> CountPurchasesAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        return await dbContext.Set<Purchase>().CountAsync();
    }

    private static CreatePurchaseRequest CreateValidPreviewRequest(long countryId)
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
            PhoneNumber = "+5511999999999",
            ZipCode = "01001-000"
        };
    }

    private static FinalizePurchaseRequest CreateValidFinalRequest(
        long countryId,
        long bookId,
        int quantity,
        decimal total,
        string? couponCode = null)
    {
        return new FinalizePurchaseRequest
        {
            Email = $"buyer-{Guid.NewGuid():N}@example.com",
            FirstName = "Jane",
            LastName = "Doe",
            Document = "52998224725",
            Address = "123 Main St",
            AddressComplement = "Apt 4B",
            City = "Springfield",
            CountryId = countryId,
            PhoneNumber = "+5511999999999",
            ZipCode = "01001-000",
            CouponCode = couponCode,
            Cart = new PurchaseCartRequest
            {
                Total = total,
                Items =
                [
                    new PurchaseCartItemRequest
                    {
                        BookId = bookId,
                        Quantity = quantity
                    }
                ]
            }
        };
    }

    private static DateTimeOffset FutureDate()
    {
        return new DateTimeOffset(DateTimeOffset.UtcNow.AddDays(30).Date, TimeSpan.Zero);
    }
}
