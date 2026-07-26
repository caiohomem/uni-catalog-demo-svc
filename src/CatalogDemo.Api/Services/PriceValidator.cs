namespace CatalogDemo.Api.Services;

public sealed class PriceValidator
{
    public const string NegativePriceCode = "PRICE_NEGATIVE";
    public const string NegativePriceMessage = "Preço não pode ser negativo";

    public PriceValidationResult Validate(decimal price)
    {
        if (price < 0)
        {
            return PriceValidationResult.Failure("Price", NegativePriceCode, NegativePriceMessage);
        }

        return PriceValidationResult.Success();
    }
}

public sealed record PriceValidationResult(bool IsValid, string? Field, string? Code, string? Message)
{
    public static PriceValidationResult Success() => new(true, null, null, null);

    public static PriceValidationResult Failure(string field, string code, string message) =>
        new(false, field, code, message);
}
