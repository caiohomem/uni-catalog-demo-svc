using CatalogDemo.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<ProductCatalog>();
builder.Services.AddSingleton<PriceValidator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var api = app.MapGroup("/api/products");

api.MapGet("/", (ProductCatalog catalog) => catalog.ListVisible());

api.MapGet("/{id:guid}", (Guid id, ProductCatalog catalog) =>
    catalog.Get(id) is { } product ? Results.Ok(product) : Results.NotFound());

api.MapPost("/", (CreateProductRequest request, ProductCatalog catalog, PriceValidator priceValidator, ILoggerFactory loggerFactory, HttpContext httpContext) =>
{
    var validation = priceValidator.Validate(request.Price);
    if (!validation.IsValid)
    {
        var logger = loggerFactory.CreateLogger("ProductValidation");
        var correlationId = httpContext.Request.Headers["X-Correlation-Id"].ToString();
        logger.LogWarning("Product creation rejected due to invalid price. CorrelationId: {CorrelationId}, Price: {Price}", correlationId, request.Price);

        var error = new V1ErrorResponse(
            Guid.NewGuid().ToString("N"),
            [new V1Error("PRICE_NEGATIVE", PriceValidator.NegativePriceMessage, 0, new Dictionary<string, string> { ["field"] = validation.Field ?? "Price" })]);

        return Results.BadRequest(error);
    }

    if (request.TaxPercentage.HasValue && (request.TaxPercentage <= 0 || request.TaxPercentage > 100))
    {
        var logger = loggerFactory.CreateLogger("ProductValidation");
        var correlationId = httpContext.Request.Headers["X-Correlation-Id"].ToString();
        logger.LogWarning("Product creation rejected due to invalid tax percentage. CorrelationId: {CorrelationId}, TaxPercentage: {TaxPercentage}", correlationId, request.TaxPercentage);

        var error = new V1ErrorResponse(
            Guid.NewGuid().ToString("N"),
            [new V1Error("TAX_PERCENTAGE_INVALID", "tax percentage must be greater than 0 and less than or equal to 100", 0, new Dictionary<string, string> { ["field"] = "TaxPercentage" })]);

        return Results.BadRequest(error);
    }

    var product = catalog.Create(request.Name, request.Category, request.Price, request.StockQuantity, request.TaxPercentage);
    return Results.Created($"/api/products/{product.Id}", product);
});

api.MapPost("/{id:guid}/discount", (Guid id, ApplyDiscountRequest request, ProductCatalog catalog) =>
{
    var product = catalog.Get(id);
    if (product is null)
    {
        return Results.NotFound();
    }

    try
    {
        var discountedPrice = catalog.ApplyDiscount(product, request.Rate);
        return Results.Ok(new { product.Id, OriginalPrice = product.Price, DiscountedPrice = discountedPrice });
    }
    catch (ArgumentOutOfRangeException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();

internal sealed record CreateProductRequest(string Name, CatalogDemo.Api.Models.Category Category, decimal Price, int StockQuantity, decimal? TaxPercentage);
internal sealed record ApplyDiscountRequest(decimal Rate);
internal sealed record V1ErrorResponse(string OperationId, IReadOnlyList<V1Error> Errors);
internal sealed record V1Error(string Code, string Message, int Type, IReadOnlyDictionary<string, string>? Properties = null);
