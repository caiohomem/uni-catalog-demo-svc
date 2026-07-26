using CatalogDemo.Api.Models;

namespace CatalogDemo.Api.Services;

public sealed class ProductCatalog
{
    /// <summary>
    /// Hard cap on any discount applied through <see cref="ApplyDiscount"/>.
    /// Intentionally documented differently in docs/functional.md (30%) to
    /// give the Discovery phase a real inconsistency to catch.
    /// </summary>
    public const decimal MaxDiscountRate = 0.20m;

    private readonly Dictionary<Guid, Product> _products = new();
    private readonly PriceValidator _priceValidator;

    public ProductCatalog() : this(new PriceValidator())
    {
    }

    public ProductCatalog(PriceValidator priceValidator)
    {
        _priceValidator = priceValidator;
        Seed();
    }

    public IReadOnlyCollection<Product> ListVisible() =>
        _products.Values.Where(p => p.IsVisible).ToList();

    public Product? Get(Guid id) => _products.GetValueOrDefault(id);

    public Product Create(string name, Category category, decimal price, int stockQuantity, decimal? taxPercentage = null)
    {
        var validation = _priceValidator.Validate(price);
        if (!validation.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, validation.Message);
        }

        if (taxPercentage.HasValue && (taxPercentage <= 0 || taxPercentage > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(taxPercentage), taxPercentage, "Tax percentage must be greater than 0 and less than or equal to 100.");
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = name,
            Category = category,
            Price = price,
            TaxPercentage = taxPercentage,
            StockQuantity = stockQuantity,
            IsActive = true,
        };
        _products[product.Id] = product;
        return product;
    }

    /// <summary>Rejects any rate above <see cref="MaxDiscountRate"/> instead of silently clamping it.</summary>
    public decimal ApplyDiscount(Product product, decimal rate)
    {
        if (rate is < 0 or > MaxDiscountRate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rate),
                rate,
                $"Discount rate must be between 0 and {MaxDiscountRate:P0}.");
        }

        return Math.Round(product.Price * (1 - rate), 2);
    }

    private void Seed()
    {
        Create("Wireless Mouse", Category.Electronics, 24.99m, 40);
        Create("Ceramic Mug", Category.HomeAndGarden, 8.50m, 0);
        Create("Cotton T-Shirt", Category.Apparel, 15.00m, 120);
        Create("Organic Coffee 250g", Category.Groceries, 6.20m, 75);
    }
}
