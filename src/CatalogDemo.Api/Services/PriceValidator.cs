namespace CatalogDemo.Api.Services;

public sealed class PriceValidator
{
    public const string NegativePriceMessage = "Preco nao pode ser negativo";

    public PriceValidationResult Validate(decimal price)
    {
        if (price < 0)
        {
            return PriceValidationResult.Failure("Price", NegativePriceMessage);
        }

        return PriceValidationResult.Success();
    }
}

public sealed record PriceValidationResult(bool IsValid, string? Field, string? Message)
{
    public static PriceValidationResult Success() => new(true, null, null);

    public static PriceValidationResult Failure(string field, string message) =>
        new(false, field, message);
}
