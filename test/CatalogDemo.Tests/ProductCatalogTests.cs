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

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(100.0001)]
    public void Create_WithInvalidTaxPercentage_Throws(decimal taxPercentage)
    {
        var catalog = new ProductCatalog();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            catalog.Create("Invalid Tax", Category.Electronics, 10m, 1, taxPercentage));
    }

    [Theory]
    [InlineData(0.0001)]
    [InlineData(50)]
    [InlineData(100)]
    public void Create_WithValidTaxPercentage_Succeeds(decimal taxPercentage)
    {
        var catalog = new ProductCatalog();

        var product = catalog.Create("Valid Tax", Category.Electronics, 10m, 1, taxPercentage);

        Assert.Equal(taxPercentage, product.TaxPercentage);
    }
}
