using CatalogDemo.Api.Models;

namespace CatalogDemo.Tests;

public class CategoryTests
{
    [Fact]
    public void CategoryEnum_ShouldContain_Mobile()
    {
        Assert.Contains(Category.Mobile, Enum.GetValues<Category>());
    }

    [Fact]
    public void CategoryKeyMapping_ShouldReturn_mobile()
    {
        Assert.Equal("mobile", Category.Mobile.ToKey());
    }

    [Fact]
    public void GETCategories_Returns_Mobile()
    {
        var categories = CategoryExtensions.GetSeedItems();

        Assert.Contains(categories, c => c.Display == "Mobile" && c.Key == "mobile" && c.Value == Category.Mobile);
    }

    [Fact]
    public void CategorySeedHelper_Exists()
    {
        var seeds = CategoryExtensions.GetSeedItems();

        Assert.NotEmpty(seeds);
        Assert.Contains(seeds, s => s.Value == Category.Mobile);
    }
}
