namespace CatalogDemo.Api.Models;

public sealed class Product
{
    public required Guid Id { get; init; }
    public required string Name { get; set; }
    public required Category Category { get; set; }
    public required decimal Price { get; set; }
    /// <summary>Optional tax percentage (0 &lt; value &lt;= 100), persisted as decimal precision/scale (recommended decimal(10,2)).</summary>
    public decimal? TaxPercentage { get; set; }
    public required int StockQuantity { get; set; }
    public required bool IsActive { get; set; }

    /// <summary>Products with no stock are hidden from the public catalogue, active flag notwithstanding.</summary>
    public bool IsVisible => IsActive && StockQuantity > 0;
}
