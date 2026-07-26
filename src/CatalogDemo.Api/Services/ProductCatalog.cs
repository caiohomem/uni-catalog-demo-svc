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
    public const int DefaultPageLimit = 10;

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

    public PagingResult<Product> ListVisible(int? offset, int? limit)
    {
        var effectiveOffset = offset ?? 0;
        var effectiveLimit = limit ?? DefaultPageLimit;

        if (effectiveOffset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), effectiveOffset, "Offset must be greater than or equal to 0.");
        }

        if (effectiveLimit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), effectiveLimit, "Limit must be greater than 0.");
        }

        var visible = _products.Values.Where(p => p.IsVisible).ToList();
        var items = visible.Skip(effectiveOffset).Take(effectiveLimit).ToList();
        var hasMore = visible.Count > effectiveOffset + items.Count;

        return new PagingResult<Product>(effectiveOffset, effectiveLimit, hasMore, items);
    }

    public Product? Get(Guid id) => _products.GetValueOrDefault(id);

    public Product Create(string name, Category category, decimal price, int stockQuantity)
    {
        var validation = _priceValidator.Validate(price);
        if (!validation.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, validation.Message);
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = name,
            Category = category,
            Price = price,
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

        Create("Laptop Stand", Category.Electronics, 32.00m, 14);
        Create("Notebook", Category.HomeAndGarden, 3.40m, 90);
        Create("Desk Lamp", Category.HomeAndGarden, 27.99m, 17);
        Create("Reusable Bottle", Category.Apparel, 12.00m, 21);
        Create("Keyboard", Category.Electronics, 54.99m, 8);
        Create("Headphones", Category.Electronics, 109.90m, 5);
        Create("Backpack", Category.Apparel, 45.00m, 32);
        Create("Tea Pack", Category.Groceries, 4.20m, 60);
        Create("Power Bank", Category.Electronics, 29.90m, 13);
        Create("Socks", Category.Apparel, 7.50m, 44);
    }
}
