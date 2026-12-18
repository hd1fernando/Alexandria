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

public class CategoryTest : IClassFixture<IntegrationTestFixture>
{
    private readonly IntegrationTestFixture _fixture;
    private readonly HttpClient _client;

    public CategoryTest(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Create_WithValidData_ShouldReturnOkAndPersistCategory()
    {
        var name = $"Fiction {Guid.NewGuid():N}";
        var request = new CreateCategoryRequest
        {
            Name = name
        };

        var response = await _client.PostAsJsonAsync("api/categories", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<CategoryResponse>>();
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);
        Assert.True(body.Data!.Id > 0);
        Assert.Equal(name, body.Data.Name);

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var persisted = await dbContext.Set<Category>().SingleOrDefaultAsync(c => c.Id == body.Data.Id);

        Assert.NotNull(persisted);
        Assert.Equal(name, persisted!.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithMissingName_ShouldReturnBadRequest(string? name)
    {
        var request = new CreateCategoryRequest
        {
            Name = name
        };

        var response = await _client.PostAsJsonAsync("api/categories", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task Create_WithDuplicateName_ShouldReturnBadRequestAndPersistOnlyOneCategory()
    {
        var name = $"Duplicate {Guid.NewGuid():N}";
        var firstRequest = new CreateCategoryRequest
        {
            Name = name
        };

        var firstResponse = await _client.PostAsJsonAsync("api/categories", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = new CreateCategoryRequest
        {
            Name = name
        };

        var response = await _client.PostAsJsonAsync("api/categories", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out var nameErrors));
        Assert.Equal(JsonValueKind.Array, nameErrors.ValueKind);
        Assert.NotEmpty(nameErrors.EnumerateArray());
        Assert.Equal("A category with this name already exists", nameErrors[0].GetString());

        using var scope = _fixture.Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlexandriaDbContext>();
        var categoriesWithName = await dbContext.Set<Category>().Where(c => c.Name == name).ToListAsync();

        Assert.Single(categoriesWithName);
    }

    [Fact]
    public async Task Create_WithDuplicateNameAfterTrimming_ShouldReturnBadRequest()
    {
        var name = $"Trimmed {Guid.NewGuid():N}";
        var firstRequest = new CreateCategoryRequest
        {
            Name = name
        };

        var firstResponse = await _client.PostAsJsonAsync("api/categories", firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var duplicateRequest = new CreateCategoryRequest
        {
            Name = $"  {name}  "
        };

        var response = await _client.PostAsJsonAsync("api/categories", duplicateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Name", out _));
    }
}
