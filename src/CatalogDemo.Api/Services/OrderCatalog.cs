using CatalogDemo.Api.Models;
using System.Collections.Concurrent;

namespace CatalogDemo.Api.Services;

public sealed class OrderCatalog
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public IReadOnlyCollection<Order> List() => _orders.Values.Select(Clone).ToList();

    public Order? GetById(Guid id) => _orders.TryGetValue(id, out var order) ? Clone(order) : null;

    public Order Create(IReadOnlyList<Guid> catalogReferences)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CatalogReferences = catalogReferences.ToList()
        };

        _orders[order.Id] = Clone(order);
        return order;
    }

    public Order? Update(Guid id, IReadOnlyList<Guid> catalogReferences)
    {
        if (!_orders.TryGetValue(id, out var existing))
        {
            return null;
        }

        var updated = new Order
        {
            Id = existing.Id,
            CatalogReferences = catalogReferences.ToList()
        };

        _orders[id] = Clone(updated);
        return updated;
    }

    public bool Delete(Guid id) => _orders.TryRemove(id, out _);

    private static Order Clone(Order order) => new()
    {
        Id = order.Id,
        CatalogReferences = order.CatalogReferences.ToList()
    };
}
