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

public class BookTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public BookTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidData_ShouldReturnOkAndPersistBook()
    {
        var (authorId, categoryId) = await CreateDependenciesAsync();
        var request = CreateValidRequest(authorId, categoryId);

        var response = await _client.PostAsJsonAsync("api/books", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<BookResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.Id > 0);
        Assert.Equal(request.Title, body.Data.Title);
        Assert.Equal(request.Summary, body.Data.Summary);
        Assert.Equal(request.TableOfContents, body.Data.TableOfContents);
        Assert.Equal(request.Price, body.Data.Price);
        Assert.Equal(request.Pages, body.Data.Pages);
        Assert.Equal(request.Isbn, body.Data.Isbn);
        Assert.Equal(request.PublicationDate, body.Data.PublicationDate);
        Assert.Equal(categoryId, body.Data.CategoryId);
        Assert.Equal(authorId, body.Data.AuthorId);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Book>().SingleOrDefaultAsync(b => b.Id == body.Data.Id);

        Assert.NotNull(persisted);
        Assert.Equal(request.Title, persisted!.Title);
        Assert.Equal(request.Summary, persisted.Summary);
        Assert.Equal(request.TableOfContents, persisted.TableOfContents);
        Assert.Equal(request.Price, persisted.Price);
        Assert.Equal(request.Pages, persisted.Pages);
        Assert.Equal(request.Isbn, persisted.Isbn);
        Assert.InRange(
            (persisted.PublicationDate - request.PublicationDate!.Value).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(1));
        Assert.Equal(categoryId, persisted.CategoryId);
        Assert.Equal(authorId, persisted.AuthorId);
    }

    [Fact]
    public async Task Create_WithInvalidData_ShouldReturnBadRequestWithFieldErrors()
    {
        var (authorId, categoryId) = await CreateDependenciesAsync();

        CreateBookRequest Invalid(Action<CreateBookRequest> configure)
        {
            var request = CreateValidRequest(authorId, categoryId);
            configure(request);
            return request;
        }

        var cases = new (CreateBookRequest Request, string Field)[]
        {
            (Invalid(r => r.Title = null), "Title"),
            (Invalid(r => r.Title = "   "), "Title"),
            (Invalid(r => r.Summary = null), "Summary"),
            (Invalid(r => r.Summary = new string('S', 501)), "Summary"),
            (Invalid(r => r.Price = null), "Price"),
            (Invalid(r => r.Price = 19.99m), "Price"),
            (Invalid(r => r.Pages = null), "Pages"),
            (Invalid(r => r.Pages = 99), "Pages"),
            (Invalid(r => r.Isbn = null), "Isbn"),
            (Invalid(r => r.PublicationDate = null), "PublicationDate"),
            (Invalid(r => r.PublicationDate = DateTimeOffset.UtcNow.AddDays(-1)), "PublicationDate"),
            (Invalid(r => r.CategoryId = null), "CategoryId"),
            (Invalid(r => r.CategoryId = 999_999_999), "CategoryId"),
            (Invalid(r => r.AuthorId = null), "AuthorId"),
            (Invalid(r => r.AuthorId = 999_999_999), "AuthorId")
        };

        foreach (var (request, field) in cases)
        {
            var response = await _client.PostAsJsonAsync("api/books", request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var content = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(content);

            Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
            Assert.True(errors.TryGetProperty(field, out _), $"Expected validation error for {field}");
        }
    }

    [Fact]
    public async Task Create_WithDuplicateTitle_ShouldReturnBadRequest()
    {
        var (authorId, categoryId) = await CreateDependenciesAsync();
        var firstRequest = CreateValidRequest(authorId, categoryId);

        var firstResponse = await _client.PostAsJsonAsync("api/books", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = CreateValidRequest(authorId, categoryId);
        duplicateRequest.Title = $"  {firstRequest.Title}  ";

        var response = await _client.PostAsJsonAsync("api/books", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Title", out var titleErrors));
        Assert.Equal("A book with this title already exists", titleErrors[0].GetString());
    }

    [Fact]
    public async Task Create_WithDuplicateIsbn_ShouldReturnBadRequest()
    {
        var (authorId, categoryId) = await CreateDependenciesAsync();
        var firstRequest = CreateValidRequest(authorId, categoryId);

        var firstResponse = await _client.PostAsJsonAsync("api/books", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = CreateValidRequest(authorId, categoryId);
        duplicateRequest.Isbn = $"  {firstRequest.Isbn}  ";

        var response = await _client.PostAsJsonAsync("api/books", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Isbn", out var isbnErrors));
        Assert.Equal("A book with this ISBN already exists", isbnErrors[0].GetString());
    }

    [Fact]
    public async Task GetById_WithExistingBook_ShouldReturnOkWithBookDetails()
    {
        var (authorId, categoryId) = await CreateDependenciesAsync();
        var request = CreateValidRequest(authorId, categoryId);

        var createResponse = await _client.PostAsJsonAsync("api/books", request);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<ApiResponse<BookResponse>>();
        Assert.NotNull(created);
        Assert.NotNull(created!.Data);
        var bookId = created.Data!.Id;

        var response = await _client.GetAsync($"api/books/{bookId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<BookResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.Equal("Book retrieved successfully", body.Message);
        Assert.NotNull(body.Data);
        Assert.Equal(bookId, body.Data!.Id);
        Assert.Equal(request.Title, body.Data.Title);
        Assert.Equal(request.Summary, body.Data.Summary);
        Assert.Equal(request.TableOfContents, body.Data.TableOfContents);
        Assert.Equal(request.Price, body.Data.Price);
        Assert.Equal(request.Pages, body.Data.Pages);
        Assert.Equal(request.Isbn, body.Data.Isbn);
        Assert.InRange(
            (body.Data.PublicationDate - request.PublicationDate!.Value).Duration(),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(1));
        Assert.Equal(categoryId, body.Data.CategoryId);
        Assert.Equal(authorId, body.Data.AuthorId);
    }

    [Fact]
    public async Task GetById_WithUnknownId_ShouldReturnNotFound()
    {
        var response = await _client.GetAsync("api/books/999999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(body);
        Assert.False(body!.Success);
        Assert.Equal("Book not found", body.Message);
        Assert.Null(body.Data);
    }

    private async Task<(long AuthorId, long CategoryId)> CreateDependenciesAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();

        var author = new Author
        {
            Name = $"Author {Guid.NewGuid():N}",
            Email = $"author-{Guid.NewGuid():N}@example.com",
            Description = "Book test author",
            RegisteredAt = DateTimeOffset.UtcNow
        };
        var category = new Category
        {
            Name = $"Category {Guid.NewGuid():N}"
        };

        dbContext.Set<Author>().Add(author);
        dbContext.Set<Category>().Add(category);
        await dbContext.SaveChangesAsync();

        return (author.Id, category.Id);
    }

    private static CreateBookRequest CreateValidRequest(long authorId, long categoryId)
    {
        return new CreateBookRequest
        {
            Title = $"Book {Guid.NewGuid():N}",
            Summary = new string('S', 500),
            TableOfContents = new string('T', 10000),
            Price = 20m,
            Pages = 100,
            Isbn = $"isbn-{Guid.NewGuid():N}",
            PublicationDate = DateTimeOffset.UtcNow.AddDays(30),
            CategoryId = categoryId,
            AuthorId = authorId
        };
    }
}
