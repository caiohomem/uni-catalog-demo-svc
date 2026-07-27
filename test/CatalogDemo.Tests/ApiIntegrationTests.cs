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
    public async Task PostProduct_NegativePrice_ReturnsBadRequestWithV1ErrorResponse()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "corr-123");
        var payload = new { name = "Invalid", category = 0, price = -1m, stockQuantity = 1 };

        var response = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("operationId", out _));
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.Equal(JsonValueKind.Array, errors.ValueKind);
        Assert.Equal(1, errors.GetArrayLength());

        var error = errors[0];
        Assert.Equal("PRICE_NEGATIVE", error.GetProperty("code").GetString());
        Assert.Equal(PriceValidator.NegativePriceMessage, error.GetProperty("message").GetString());
        Assert.Equal("Price", error.GetProperty("properties").GetProperty("field").GetString());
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
    public async Task ProductSerialization_ShouldInclude_CategoryMobile()
    {
        using var client = _factory.CreateClient();
        var payload = new { name = "Phone", category = 4, price = 1200m, stockQuantity = 3 };

        var postResponse = await client.PostAsJsonAsync("/api/products/", payload);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        var created = await postResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, created.GetProperty("category").GetInt32());

        var id = created.GetProperty("id").GetGuid();
        var getResponse = await client.GetAsync($"/api/products/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetched = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, fetched.GetProperty("category").GetInt32());
    }

    [Fact]
    public async Task ProductToCategory_EndToEnd_Mobile()
    {
        using var client = _factory.CreateClient();
        var payload = new { name = "Tablet", category = 4, price = 850m, stockQuantity = 5 };

        var postResponse = await client.PostAsJsonAsync("/api/products/", payload);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        var listResponse = await client.GetAsync("/api/products/?offset=0&limit=50");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var json = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        var items = json.GetProperty("items");
        Assert.Contains(items.EnumerateArray(), item =>
            item.GetProperty("name").GetString() == "Tablet" &&
            item.GetProperty("category").GetInt32() == 4);
    }

    [Fact]
    public async Task GetProducts_DefaultLimitAndPaging()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/products/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, json.GetProperty("offset").GetInt32());
        Assert.Equal(10, json.GetProperty("limit").GetInt32());
        Assert.True(json.TryGetProperty("hasMore", out _));
        Assert.True(json.TryGetProperty("items", out var items));
        Assert.Equal(JsonValueKind.Array, items.ValueKind);
    }

    [Fact]
    public async Task GetProducts_WithOffsetAndLimit_ReturnsCorrectPage()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/products/?offset=1&limit=3");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, json.GetProperty("offset").GetInt32());
        Assert.Equal(3, json.GetProperty("limit").GetInt32());
        Assert.Equal(3, json.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task GetProducts_OffsetBeyondEnd_ReturnsEmptyAndHasMoreFalse()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/products/?offset=999&limit=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, json.GetProperty("items").GetArrayLength());
        Assert.False(json.GetProperty("hasMore").GetBoolean());
    }

    [Theory]
    [InlineData("/api/products/?limit=0")]
    [InlineData("/api/products/?limit=-1")]
    [InlineData("/api/products/?offset=-1")]
    [InlineData("/api/products/?limit=abc")]
    public async Task GetProducts_InvalidParams_ReturnsV1ErrorResponse(string path)
    {
        using var client = _factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Correlation-Id", "corr-123");
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.True(errors.GetArrayLength() > 0);
    }

    [Fact]
    public async Task OpenApi_ResponseMatchesSchema()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var get = json.GetProperty("paths").GetProperty("/api/products").GetProperty("get");
        Assert.True(get.TryGetProperty("parameters", out _));
    }
}
