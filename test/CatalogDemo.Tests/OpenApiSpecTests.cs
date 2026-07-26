using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CatalogDemo.Tests;

public class OpenApiSpecTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OpenApiSpecTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task POST_api_products_Contains400V1ErrorResponse()
    {
        using var client = _factory.WithWebHostBuilder(_ =>
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        }).CreateClient();

        var spec = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var post = spec
            .GetProperty("paths")
            .GetProperty("/api/products/")
            .GetProperty("post");

        var responses = post.GetProperty("responses");
        Assert.True(responses.TryGetProperty("400", out var badRequest));

        var appJsonSchema = badRequest
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema");

        Assert.Equal("V1ErrorResponse", appJsonSchema.GetProperty("$ref").GetString()?.Split('/').Last());
    }
}
