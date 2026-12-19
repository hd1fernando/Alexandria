using System.Net;
using System.Net.Http.Json;
using Alexandria.Data;
using Alexandria.Data.Entities;
using Alexandria.IntegrationTest.Configurations;
using Alexandria.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Alexandria.IntegrationTest.Controllers;

public class BookListTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public BookListTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_WithRegisteredBooks_ShouldReturnOkWithIdsAndTitles()
    {
        var books = await SeedBooksAsync();

        var response = await _client.GetAsync("api/books");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<List<BookListItemResponse>>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);
        Assert.Equal(books.Count, body.Data!.Count);

        foreach (var book in books)
        {
            var item = Assert.Single(body.Data, b => b.Id == book.Id);
            Assert.Equal(book.Title, item.Title);
        }

        Assert.Equal(
            books.Select(book => book.Title).OrderBy(title => title),
            body.Data.Select(book => book.Title));
    }

    private async Task<List<Book>> SeedBooksAsync()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();

        var author = new Author
        {
            Name = $"List Author {Guid.NewGuid():N}",
            Email = $"list-author-{Guid.NewGuid():N}@example.com",
            Description = "Book list test author",
            RegisteredAt = DateTimeOffset.UtcNow
        };
        var category = new Category
        {
            Name = $"List Category {Guid.NewGuid():N}"
        };

        dbContext.Set<Author>().Add(author);
        dbContext.Set<Category>().Add(category);
        await dbContext.SaveChangesAsync();

        var suffix = Guid.NewGuid().ToString("N");
        var books = new List<Book>
        {
            CreateBook($"Beta {suffix}", author.Id, category.Id),
            CreateBook($"Alpha {suffix}", author.Id, category.Id),
            CreateBook($"Gamma {suffix}", author.Id, category.Id)
        };

        dbContext.Set<Book>().AddRange(books);
        await dbContext.SaveChangesAsync();

        return books;
    }

    private static Book CreateBook(string title, long authorId, long categoryId)
    {
        return new Book
        {
            Title = title,
            Summary = "Book list summary",
            Price = 20m,
            Pages = 100,
            Isbn = $"list-isbn-{Guid.NewGuid():N}",
            PublicationDate = DateTimeOffset.UtcNow.AddDays(30),
            CategoryId = categoryId,
            AuthorId = authorId
        };
    }
}
