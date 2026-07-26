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
    public async Task PostProduct_NegativePrice_ReturnsBadRequestWithReadableMessage()
    {
        using var client = _factory.CreateClient();
        var payload = new { name = "Invalid", category = 0, price = -1m, stockQuantity = 1 };

        var response = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.True(errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0);
        var message = errors[0].GetProperty("message").GetString();
        Assert.Contains(PriceValidator.NegativePriceMessage, message);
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

    [Fact]
    public async Task PostProduct_WithValidTaxPercentage_PersistsAndReturnsTaxPercentage()
    {
        using var client = _factory.CreateClient();
        var payload = new { name = "Taxed", category = 0, price = 10m, stockQuantity = 2, taxPercentage = 17.5m };

        var response = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal(17.5m, created.GetProperty("taxPercentage").GetDecimal());

        var getResponse = await client.GetAsync($"/api/products/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(17.5m, fetched.GetProperty("taxPercentage").GetDecimal());
    }

    [Fact]
    public async Task PostProduct_WithZeroTaxPercentage_ReturnsBadRequestWithTaxFieldError()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "test-correlation-id");
        var payload = new { name = "Invalid Tax", category = 0, price = 10m, stockQuantity = 2, taxPercentage = 0m };

        var response = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = json.GetProperty("errors");
        Assert.True(errors.GetArrayLength() > 0);
        var first = errors[0];
        Assert.Equal("TAX_PERCENTAGE_INVALID", first.GetProperty("code").GetString());
        Assert.Equal("TaxPercentage", first.GetProperty("properties").GetProperty("field").GetString());
    }
}
