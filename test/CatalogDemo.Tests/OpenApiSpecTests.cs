using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CatalogDemo.Tests;

public class OpenApiSpecTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OpenApiSpecTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(_ => { });
    }

    [Fact]
    public async Task POST_api_products_Contains400V1ErrorResponse()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var post = doc.RootElement
            .GetProperty("paths")
            .GetProperty("/api/products/")
            .GetProperty("post");

        var responses = post.GetProperty("responses");
        Assert.True(responses.TryGetProperty("400", out var badRequest));

        var schemaRef = badRequest
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema")
            .GetProperty("$ref")
            .GetString();

        Assert.Equal("#/components/schemas/V1ErrorResponse", schemaRef);
    }
}
