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

public class AuthorTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public AuthorTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    public static TheoryData<CreateAuthorRequest> InvalidRequests => new()
    {
        new CreateAuthorRequest { Name = null, Email = "valid@example.com", Description = "Descrição" },
        new CreateAuthorRequest { Name = "Autor", Email = null, Description = "Descrição" },
        new CreateAuthorRequest { Name = "Autor", Email = "email-invalido", Description = "Descrição" },
        new CreateAuthorRequest { Name = "Autor", Email = "valid@example.com", Description = null },
        new CreateAuthorRequest { Name = "Autor", Email = "valid@example.com", Description = new string('a', 401) }
    };

    [Fact]
    public async Task Create_WithValidData_ShouldReturnOkAndPersistAuthor()
    {
        var request = new CreateAuthorRequest
        {
            Name = "Machado de Assis",
            Email = "machado@example.com",
            Description = "Escritor brasileiro."
        };

        var response = await _client.PostAsJsonAsync("api/authors", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthorResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.Id > 0);
        Assert.Equal(request.Name, body.Data.Name);
        Assert.Equal(request.Email, body.Data.Email);
        Assert.Equal(request.Description, body.Data.Description);
        Assert.NotEqual(default, body.Data.RegisteredAt);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Author>().SingleOrDefaultAsync(a => a.Id == body.Data.Id);

        Assert.NotNull(persisted);
        Assert.Equal(request.Name, persisted!.Name);
        Assert.Equal(request.Email, persisted.Email);
        Assert.Equal(request.Description, persisted.Description);
        Assert.NotEqual(default, persisted.RegisteredAt);
    }

    [Fact]
    public async Task Create_WithDuplicateEmail_ShouldReturnBadRequestAndPersistOnlyOneAuthor()
    {
        var email = $"duplicate-{Guid.NewGuid():N}@example.com";
        var firstRequest = new CreateAuthorRequest
        {
            Name = "First Author",
            Email = email,
            Description = "First author with the email."
        };

        var firstResponse = await _client.PostAsJsonAsync("api/authors", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = new CreateAuthorRequest
        {
            Name = "Second Author",
            Email = email,
            Description = "Second author with the same email."
        };

        var response = await _client.PostAsJsonAsync("api/authors", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Email", out var emailErrors));
        Assert.Equal(JsonValueKind.Array, emailErrors.ValueKind);
        Assert.NotEmpty(emailErrors.EnumerateArray());
        Assert.Equal("An author with this email already exists", emailErrors[0].GetString());

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var authorsWithEmail = await dbContext.Set<Author>().Where(a => a.Email == email).ToListAsync();

        Assert.Single(authorsWithEmail);
        Assert.Equal(firstRequest.Name, authorsWithEmail[0].Name);
    }

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Create_WithInvalidData_ShouldReturnBadRequest(CreateAuthorRequest request)
    {
        var response = await _client.PostAsJsonAsync("api/authors", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out _));
    }
}
