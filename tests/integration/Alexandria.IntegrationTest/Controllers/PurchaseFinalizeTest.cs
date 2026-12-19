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

public class PurchaseFinalizeTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public PurchaseFinalizeTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidCart_ShouldReturnCreatedWithLocationAndPersistPurchase()
    {
        var countryId = await CreateCountryAsync();
        var stateId = await CreateStateAsync(countryId);
        var firstBook = await CreateBookAsync(20m);
        var secondBook = await CreateBookAsync(35.50m);
        var request = CreateValidFinalRequest(
            countryId,
            stateId,
            [
                new PurchaseCartItemRequest { BookId = firstBook.Id, Quantity = 2 },
                new PurchaseCartItemRequest { BookId = secondBook.Id, Quantity = 1 }
            ],
            total: 75.50m);
        request.FirstName = "  Jane  ";
        request.Document = "529.982.247-25";

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<PurchaseCreatedResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Purchase created successfully", body.Message);
        Assert.NotNull(body.Data);

        var purchase = body.Data!;
        Assert.True(purchase.Id > 0);
        Assert.EndsWith($"/api/purchases/{purchase.Id}", response.Headers.Location.ToString());
        Assert.Equal("Initiated", purchase.Status);
        Assert.Equal(request.Email, purchase.Email);
        Assert.Equal("Jane", purchase.FirstName);
        Assert.Equal("Doe", purchase.LastName);
        Assert.Equal("52998224725", purchase.Document);
        Assert.Equal(request.Address, purchase.Address);
        Assert.Equal(request.AddressComplement, purchase.AddressComplement);
        Assert.Equal(request.City, purchase.City);
        Assert.Equal(countryId, purchase.CountryId);
        Assert.Equal(stateId, purchase.StateId);
        Assert.Equal(request.PhoneNumber, purchase.PhoneNumber);
        Assert.Equal(request.ZipCode, purchase.ZipCode);
        Assert.Equal(75.50m, purchase.Total);
        Assert.Equal(2, purchase.Items.Count);
        Assert.Contains(purchase.Items, i => i.BookId == firstBook.Id && i.Quantity == 2 && i.UnitPrice == 20m);
        Assert.Contains(purchase.Items, i => i.BookId == secondBook.Id && i.Quantity == 1 && i.UnitPrice == 35.50m);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Purchase>()
            .Include(p => p.Items)
            .SingleOrDefaultAsync(p => p.Id == purchase.Id);

        Assert.NotNull(persisted);
        Assert.Equal("Initiated", persisted!.Status);
        Assert.Equal(request.Email, persisted.Email);
        Assert.Equal("Jane", persisted.FirstName);
        Assert.Equal("Doe", persisted.LastName);
        Assert.Equal("52998224725", persisted.Document);
        Assert.Equal(request.Address, persisted.Address);
        Assert.Equal(request.AddressComplement, persisted.AddressComplement);
        Assert.Equal(request.City, persisted.City);
        Assert.Equal(countryId, persisted.CountryId);
        Assert.Equal(stateId, persisted.StateId);
        Assert.Equal(request.PhoneNumber, persisted.PhoneNumber);
        Assert.Equal(request.ZipCode, persisted.ZipCode);
        Assert.Equal(75.50m, persisted.Total);
        Assert.Equal(2, persisted.Items.Count);
        Assert.Contains(persisted.Items, i => i.BookId == firstBook.Id && i.Quantity == 2 && i.UnitPrice == 20m);
        Assert.Contains(persisted.Items, i => i.BookId == secondBook.Id && i.Quantity == 1 && i.UnitPrice == 35.50m);
    }

    [Fact]
    public async Task Create_WithTotalDifferentFromCalculatedTotal_ShouldReturnBadRequestAndNotPersist()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var request = CreateValidFinalRequest(
            countryId,
            items:
            [
                new PurchaseCartItemRequest { BookId = book.Id, Quantity = 1 }
            ],
            total: 19.99m);
        var purchaseCountBefore = await CountPurchasesAsync();

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);

        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Cart.Total", out var totalErrors));
        Assert.Equal("Cart total must match the calculated total", totalErrors[0].GetString());
        Assert.Equal(purchaseCountBefore, await CountPurchasesAsync());
    }

    [Fact]
    public async Task Create_WithInvalidCartItemsAndTotal_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);

        var cases = new (FinalizePurchaseRequest Request, string Field, string Message)[]
        {
            (CreateValidFinalRequest(countryId, items: [new PurchaseCartItemRequest { BookId = book.Id, Quantity = 1 }], total: 0m), "Cart.Total", "Total must be greater than zero"),
            (CreateValidFinalRequest(countryId, items: [new PurchaseCartItemRequest { BookId = 999_999_999, Quantity = 1 }], total: 20m), "Cart.Items[0].BookId", "Book does not exist"),
            (CreateValidFinalRequest(countryId, items: [new PurchaseCartItemRequest { BookId = book.Id, Quantity = 0 }], total: 20m), "Cart.Items[0].Quantity", "Quantity must be greater than zero")
        };

        foreach (var (request, field, message) in cases)
        {
            var response = await _client.PostAsJsonAsync("api/purchases", request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();
            using var json = JsonDocument.Parse(content);

            Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
            Assert.True(errors.TryGetProperty(field, out var fieldErrors), $"Expected validation error for {field}");
            Assert.Equal(message, fieldErrors[0].GetString());
        }
    }

    [Fact]
    public async Task Create_WithMissingRequiredCartData_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);

        var requestWithoutCart = CreateValidFinalRequest(countryId);
        requestWithoutCart.Cart = null;

        var requestWithEmptyItems = CreateValidFinalRequest(countryId);
        requestWithEmptyItems.Cart!.Items = [];

        var requestWithoutTotal = CreateValidFinalRequest(countryId);
        requestWithoutTotal.Cart!.Total = null;

        var requestWithoutBook = CreateValidFinalRequest(countryId);
        requestWithoutBook.Cart!.Items = [new PurchaseCartItemRequest { BookId = null, Quantity = 1 }];

        var requestWithoutQuantity = CreateValidFinalRequest(countryId);
        requestWithoutQuantity.Cart!.Items = [new PurchaseCartItemRequest { BookId = book.Id, Quantity = null }];

        var cases = new (FinalizePurchaseRequest Request, string Field)[]
        {
            (requestWithoutCart, "Cart"),
            (requestWithEmptyItems, "Cart.Items"),
            (requestWithoutTotal, "Cart.Total"),
            (requestWithoutBook, "Cart.Items[0].BookId"),
            (requestWithoutQuantity, "Cart.Items[0].Quantity")
        };

        foreach (var (request, field) in cases)
        {
            var response = await _client.PostAsJsonAsync("api/purchases", request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();
            using var json = JsonDocument.Parse(content);

            Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
            Assert.True(errors.TryGetProperty(field, out _), $"Expected validation error for {field}");
        }
    }

    [Fact]
    public async Task Create_WithInvalidProfile_ShouldReturnBadRequest()
    {
        var countryId = await CreateCountryAsync();
        var book = await CreateBookAsync(20m);
        var request = CreateValidFinalRequest(
            countryId,
            items:
            [
                new PurchaseCartItemRequest { BookId = book.Id, Quantity = 1 }
            ],
            total: 20m);
        request.Document = "529.982.247-26";

        var response = await _client.PostAsJsonAsync("api/purchases", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);

        Assert.True(json.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Document", out var documentErrors));
        Assert.Equal("Document must be a valid CPF or CNPJ", documentErrors[0].GetString());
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

    private async Task<Book> CreateBookAsync(decimal price)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();

        var author = new Author
        {
            Name = $"Final Author {Guid.NewGuid():N}",
            Email = $"final-author-{Guid.NewGuid():N}@example.com",
            Description = "Final purchase test author",
            RegisteredAt = DateTimeOffset.UtcNow
        };
        var category = new Category
        {
            Name = $"Final Category {Guid.NewGuid():N}"
        };

        dbContext.Set<Author>().Add(author);
        dbContext.Set<Category>().Add(category);
        await dbContext.SaveChangesAsync();

        var book = new Book
        {
            Title = $"Final Book {Guid.NewGuid():N}",
            Summary = "Final purchase test book",
            TableOfContents = "# Contents",
            Price = price,
            Pages = 100,
            Isbn = $"final-isbn-{Guid.NewGuid():N}",
            PublicationDate = DateTimeOffset.UtcNow.AddDays(30),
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

    private static FinalizePurchaseRequest CreateValidFinalRequest(
        long countryId,
        long? stateId = null,
        List<PurchaseCartItemRequest>? items = null,
        decimal? total = 20m)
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
            StateId = stateId,
            PhoneNumber = "+5511999999999",
            ZipCode = "01001-000",
            Cart = new PurchaseCartRequest
            {
                Total = total,
                Items = items
            }
        };
    }
}
