using CatalogDemo.Api.Services;

namespace CatalogDemo.Tests;

public class OrderCatalogTests
{
    [Fact]
    public void CreateGetUpdateDelete_WorksAsExpected()
    {
        var catalog = new OrderCatalog();
        var refs1 = new[] { Guid.NewGuid(), Guid.NewGuid() };

        var created = catalog.Create(refs1);
        var got = catalog.GetById(created.Id);

        Assert.NotNull(got);
        Assert.Equal(refs1, got!.CatalogReferences);

        var refs2 = new[] { Guid.NewGuid() };
        var updated = catalog.Update(created.Id, refs2);
        Assert.NotNull(updated);
        Assert.Equal(refs2, updated!.CatalogReferences);

        var deleted = catalog.Delete(created.Id);
        Assert.True(deleted);
        Assert.Null(catalog.GetById(created.Id));
    }

    [Fact]
    public void UpdateDelete_MissingOrder_ReturnsExpectedSemantics()
    {
        var catalog = new OrderCatalog();
        Assert.Null(catalog.Update(Guid.NewGuid(), []));
        Assert.False(catalog.Delete(Guid.NewGuid()));
    }

    [Fact]
    public void Reinstantiation_StartsEmpty()
    {
        var catalog1 = new OrderCatalog();
        catalog1.Create([Guid.NewGuid()]);

        var catalog2 = new OrderCatalog();
        Assert.Empty(catalog2.List());
    }
}
