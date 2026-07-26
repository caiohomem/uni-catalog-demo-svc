namespace CatalogDemo.Api.Services;

public sealed class PriceValidator
{
    public const string NegativePriceMessage = "Preco nao pode ser negativo";

    public PriceValidationResult Validate(decimal price)
    {
        if (price < 0)
        {
            return PriceValidationResult.Failure("PRICE_NEGATIVE", "Price", NegativePriceMessage);
        }

        return PriceValidationResult.Success();
    }
}

public sealed record PriceValidationResult(bool IsValid, string? Code, string? Field, string? Message)
{
    public static PriceValidationResult Success() => new(true, null, null, null);

    public static PriceValidationResult Failure(string code, string field, string message) =>
        new(false, code, field, message);
}
