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

api.MapGet("/", (string? offset, string? limit, ProductCatalog catalog, ILoggerFactory loggerFactory, HttpContext httpContext) =>
{
    try
    {
        // Bound as strings and parsed manually (rather than int?) so a
        // non-numeric value like "abc" hits the same ArgumentOutOfRangeException
        // + V1ErrorResponse path below, instead of failing minimal-API model
        // binding first and returning a raw text/plain framework exception.
        int? parsedOffset = ParseQueryInt(offset, "offset");
        int? parsedLimit = ParseQueryInt(limit, "limit");

        return Results.Ok(catalog.ListVisible(parsedOffset, parsedLimit));
    }
    catch (ArgumentOutOfRangeException ex)
    {
        var logger = loggerFactory.CreateLogger("ProductValidation");
        var correlationId = httpContext.Request.Headers["X-Correlation-Id"].ToString();
        logger.LogWarning("Product listing rejected due to invalid paging. CorrelationId: {CorrelationId}, Offset: {Offset}, Limit: {Limit}", correlationId, offset, limit);

        var field = ex.ParamName is "offset" ? "offset" : "limit";
        var code = ex.ParamName is "offset" ? "PAGING_OFFSET_INVALID" : "PAGING_LIMIT_INVALID";

        var error = new V1ErrorResponse(
            Guid.NewGuid().ToString("N"),
            [new V1Error(code, ex.Message, 0, new Dictionary<string, string> { ["field"] = field })]);

        return Results.BadRequest(error);
    }
});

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
            [new V1Error(validation.Code ?? "PRICE_NEGATIVE", PriceValidator.NegativePriceMessage, 0, new Dictionary<string, string> { ["field"] = validation.Field ?? "Price" })]);

        return Results.BadRequest(error);
    }

    var product = catalog.Create(request.Name, request.Category, request.Price, request.StockQuantity);
    return Results.Created($"/api/products/{product.Id}", product);
})
.Produces(StatusCodes.Status201Created)
.Produces<V1ErrorResponse>(StatusCodes.Status400BadRequest)
.WithOpenApi();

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

static int? ParseQueryInt(string? value, string paramName)
{
    if (string.IsNullOrEmpty(value))
    {
        return null;
    }

    if (!int.TryParse(value, out var parsed))
    {
        throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} must be a valid integer.");
    }

    return parsed;
}

internal sealed record CreateProductRequest(string Name, CatalogDemo.Api.Models.Category Category, decimal Price, int StockQuantity);
internal sealed record ApplyDiscountRequest(decimal Rate);
internal sealed record V1ErrorResponse(string OperationId, IReadOnlyList<V1Error> Errors);
internal sealed record V1Error(string Code, string Message, int Type, IReadOnlyDictionary<string, string>? Properties = null);
