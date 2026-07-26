using CatalogDemo.Api.Services;

namespace CatalogDemo.Tests;

public class PriceValidatorTests
{
    [Fact]
    public void Validate_NegativePrice_ReturnsFailure()
    {
        var validator = new PriceValidator();

        var result = validator.Validate(-1m);

        Assert.False(result.IsValid);
        Assert.Equal("PRICE_NEGATIVE", result.Code);
        Assert.Equal("Price", result.Field);
        Assert.Equal("Preco nao pode ser negativo", result.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10.5)]
    public void Validate_ZeroOrPositivePrice_ReturnsSuccess(decimal price)
    {
        var validator = new PriceValidator();

        var result = validator.Validate(price);

        Assert.True(result.IsValid);
        Assert.Null(result.Code);
        Assert.Null(result.Field);
        Assert.Null(result.Message);
    }
}
