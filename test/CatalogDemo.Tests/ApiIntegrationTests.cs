using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CatalogDemo.Api.Services;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CatalogDemo.Tests;

public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostCreateProduct_NegativePrice_Returns400AndV1ErrorResponse()
    {
        using var client = _factory.CreateClient();
        var payload = new { name = "Invalid", category = 0, price = -1m, stockQuantity = 1 };

        var response = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.True(errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0);

        var error = errors[0];
        Assert.Equal(PriceValidator.NegativePriceCode, error.GetProperty("code").GetString());
        Assert.Equal(PriceValidator.NegativePriceMessage, error.GetProperty("message").GetString());
        var properties = error.GetProperty("properties");
        Assert.Equal("Price", properties.GetProperty("field").GetString());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10.5)]
    public async Task PostProduct_ZeroOrPositivePrice_CreatesProduct(decimal price)
    {
        using var client = _factory.CreateClient();
        var payload = new { name = $"Valid-{price}", category = 0, price, stockQuantity = 2 };

        var response = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        var getResponse = await client.GetAsync($"/api/products/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }
}
