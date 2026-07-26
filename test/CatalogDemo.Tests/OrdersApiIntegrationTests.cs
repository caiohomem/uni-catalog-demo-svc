using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CatalogDemo.Tests;

public class OrdersApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OrdersApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OrdersCrudAndList_Workflow()
    {
        using var client = _factory.CreateClient();
        var createPayload = new { catalogReferences = new[] { Guid.NewGuid(), Guid.NewGuid() } };

        var createResponse = await client.PostAsJsonAsync("/api/orders/", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        var getResponse = await client.GetAsync($"/api/orders/{id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updatePayload = new { catalogReferences = new[] { Guid.NewGuid() } };
        var putResponse = await client.PutAsJsonAsync($"/api/orders/{id}", updatePayload);
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        var listResponse = await client.GetAsync("/api/orders/");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(list.ValueKind == JsonValueKind.Array);

        var deleteResponse = await client.DeleteAsync($"/api/orders/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getAfterDelete = await client.GetAsync($"/api/orders/{id}");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    public async Task InvalidPayload_ReturnsBadRequestWithV1ErrorResponse()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/orders/", new { catalogReferences = (Guid[]?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.True(errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0);
    }
}
