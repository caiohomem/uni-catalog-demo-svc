using CatalogDemo.Api.Models;
using CatalogDemo.Api.Services;

namespace CatalogDemo.Tests;

public class ProductCatalogTests
{
    [Fact]
    public void ApplyDiscount_AtMaxRate_Succeeds()
    {
        var catalog = new ProductCatalog();
        var product = catalog.Create("Test", Category.Electronics, 100m, 5);

        var price = catalog.ApplyDiscount(product, ProductCatalog.MaxDiscountRate);

        Assert.Equal(80m, price);
    }

    [Fact]
    public void ApplyDiscount_AboveMaxRate_Throws()
    {
        var catalog = new ProductCatalog();
        var product = catalog.Create("Test", Category.Electronics, 100m, 5);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => catalog.ApplyDiscount(product, ProductCatalog.MaxDiscountRate + 0.01m));
    }

    [Fact]
    public void ListVisible_ExcludesOutOfStockProducts()
    {
        var catalog = new ProductCatalog();
        var outOfStock = catalog.Create("No Stock", Category.Groceries, 5m, 0);

        var visible = catalog.ListVisible();

        Assert.DoesNotContain(visible, p => p.Id == outOfStock.Id);
    }

    [Fact]
    public void Create_WithNegativePrice_Throws()
    {
        var catalog = new ProductCatalog();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            catalog.Create("Invalid", Category.Electronics, -1m, 1));
    }

    [Fact]
    public void ProductCategoryProperty_ShouldAccept_Mobile()
    {
        var catalog = new ProductCatalog();

        var product = catalog.Create("Smartphone", Category.Mobile, 999m, 5);

        Assert.Equal(Category.Mobile, product.Category);
    }

    [Fact]
    public void Pagination_ReturnsFirstPage_WhenNoParams()
    {
        var catalog = new ProductCatalog();

        var page = catalog.ListVisible(null, null);

        Assert.Equal(0, page.Offset);
        Assert.Equal(ProductCatalog.DefaultPageLimit, page.Limit);
        Assert.True(page.Items.Count <= ProductCatalog.DefaultPageLimit);
    }

    [Fact]
    public void Pagination_AppliesFiltersBeforePaging()
    {
        var catalog = new ProductCatalog();
        catalog.Create("Hidden", Category.Groceries, 10m, 0);

        var page = catalog.ListVisible(0, 50);

        Assert.DoesNotContain(page.Items, p => p.StockQuantity <= 0);
    }

    [Fact]
    public void Pagination_HasMoreFlag_IsCorrect()
    {
        var catalog = new ProductCatalog();

        var first = catalog.ListVisible(0, 2);
        var last = catalog.ListVisible(1000, 2);

        Assert.True(first.HasMore);
        Assert.False(last.HasMore);
    }

    [Fact]
    public void Pagination_OffsetBeyondEnd_ReturnsEmpty()
    {
        var catalog = new ProductCatalog();

        var page = catalog.ListVisible(999, 10);

        Assert.Empty(page.Items);
        Assert.False(page.HasMore);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, -1)]
    public void Pagination_InvalidLimitOrOffset_ThrowsArgumentOutOfRange(int offset, int limit)
    {
        var catalog = new ProductCatalog();

        Assert.Throws<ArgumentOutOfRangeException>(() => catalog.ListVisible(offset, limit));
    }
}
