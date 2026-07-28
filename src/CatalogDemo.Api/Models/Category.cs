namespace CatalogDemo.Api.Models;

public enum Category
{
    Electronics,
    Groceries,
    HomeAndGarden,
    Apparel,
    Mobile,
}

public static class CategoryExtensions
{
    public static string ToKey(this Category category) => category switch
    {
        Category.Electronics => "electronics",
        Category.Groceries => "groceries",
        Category.HomeAndGarden => "home-and-garden",
        Category.Apparel => "apparel",
        Category.Mobile => "mobile",
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown category."),
    };

    public static IReadOnlyList<CategorySeedItem> GetSeedItems() =>
    [
        new(Category.Electronics, "Electronics", Category.Electronics.ToKey()),
        new(Category.Groceries, "Groceries", Category.Groceries.ToKey()),
        new(Category.HomeAndGarden, "HomeAndGarden", Category.HomeAndGarden.ToKey()),
        new(Category.Apparel, "Apparel", Category.Apparel.ToKey()),
        new(Category.Mobile, "Mobile", Category.Mobile.ToKey()),
    ];
}

/// <summary>
/// Helper for future DB migrations/seeds in environments where categories are persisted.
/// Use <see cref="CategoryExtensions.GetSeedItems"/> to seed a stable display/key pair,
/// including the Mobile category with key "mobile".
/// </summary>
public sealed record CategorySeedItem(Category Value, string Display, string Key);
