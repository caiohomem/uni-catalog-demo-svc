namespace CatalogDemo.Api.Models;

/// <summary>
/// Represents an order stored in memory.
/// </summary>
public sealed class Order
{
    /// <summary>
    /// Server-generated identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// References to product catalog items.
    /// </summary>
    public List<Guid> CatalogReferences { get; set; } = [];
}

/// <summary>
/// Request payload to create an order.
/// </summary>
public sealed record OrderCreateRequest(IReadOnlyList<Guid>? CatalogReferences);

/// <summary>
/// Request payload to update an order.
/// </summary>
public sealed record OrderUpdateRequest(IReadOnlyList<Guid>? CatalogReferences);

/// <summary>
/// Response payload for order endpoints.
/// </summary>
public sealed record OrderResponse(Guid Id, IReadOnlyList<Guid> CatalogReferences);
