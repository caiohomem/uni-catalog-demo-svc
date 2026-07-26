using CatalogDemo.Api.Models;
using CatalogDemo.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<ProductCatalog>();
builder.Services.AddSingleton<OrderCatalog>();
builder.Services.AddSingleton<PriceValidator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var productsApi = app.MapGroup("/api/products");

productsApi.MapGet("/", (ProductCatalog catalog) => catalog.ListVisible())
    .WithName("ListProducts")
    .WithSummary("Lista produtos visíveis")
    .Produces<IReadOnlyCollection<Product>>(StatusCodes.Status200OK);

productsApi.MapGet("/{id:guid}", (Guid id, ProductCatalog catalog) =>
    catalog.Get(id) is { } product ? Results.Ok(product) : Results.NotFound())
    .WithName("GetProductById")
    .WithSummary("Obtém produto por ID")
    .Produces<Product>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

productsApi.MapPost("/", (CreateProductRequest request, ProductCatalog catalog, PriceValidator priceValidator, ILoggerFactory loggerFactory, HttpContext httpContext) =>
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

    var product = catalog.Create(request.Name, request.Category, request.Price, request.StockQuantity);
    return Results.Created($"/api/products/{product.Id}", product);
})
.WithName("CreateProduct")
.WithSummary("Cria produto")
.Produces<Product>(StatusCodes.Status201Created)
.Produces<V1ErrorResponse>(StatusCodes.Status400BadRequest);

productsApi.MapPost("/{id:guid}/discount", (Guid id, ApplyDiscountRequest request, ProductCatalog catalog) =>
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
})
.WithName("ApplyDiscount")
.WithSummary("Calcula desconto")
.Produces(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status400BadRequest);

var ordersApi = app.MapGroup("/api/orders");

ordersApi.MapGet("/", (OrderCatalog catalog) =>
    Results.Ok(catalog.List().Select(MapToResponse)))
    .WithName("ListOrders")
    .WithSummary("Lista pedidos")
    .Produces<IEnumerable<OrderResponse>>(StatusCodes.Status200OK);

ordersApi.MapGet("/{id:guid}", (Guid id, OrderCatalog catalog) =>
    catalog.GetById(id) is { } order ? Results.Ok(MapToResponse(order)) : Results.NotFound())
    .WithName("GetOrderById")
    .WithSummary("Obtém pedido por ID")
    .Produces<OrderResponse>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

ordersApi.MapPost("/", (OrderCreateRequest request, OrderCatalog catalog, ILoggerFactory loggerFactory, HttpContext httpContext) =>
{
    var validationError = ValidateOrderReferences(request.CatalogReferences, loggerFactory, httpContext, "OrderCreateValidation");
    if (validationError is not null)
    {
        return Results.BadRequest(validationError);
    }

    var order = catalog.Create(request.CatalogReferences ?? []);
    return Results.Created($"/api/orders/{order.Id}", MapToResponse(order));
})
.WithName("CreateOrder")
.WithSummary("Cria pedido")
.Produces<OrderResponse>(StatusCodes.Status201Created)
.Produces<V1ErrorResponse>(StatusCodes.Status400BadRequest);

ordersApi.MapPut("/{id:guid}", (Guid id, OrderUpdateRequest request, OrderCatalog catalog, ILoggerFactory loggerFactory, HttpContext httpContext) =>
{
    var validationError = ValidateOrderReferences(request.CatalogReferences, loggerFactory, httpContext, "OrderUpdateValidation");
    if (validationError is not null)
    {
        return Results.BadRequest(validationError);
    }

    var updated = catalog.Update(id, request.CatalogReferences ?? []);
    return updated is null ? Results.NotFound() : Results.Ok(MapToResponse(updated));
})
.WithName("UpdateOrder")
.WithSummary("Atualiza pedido")
.Produces<OrderResponse>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.Produces<V1ErrorResponse>(StatusCodes.Status400BadRequest);

ordersApi.MapDelete("/{id:guid}", (Guid id, OrderCatalog catalog) =>
    catalog.Delete(id) ? Results.NoContent() : Results.NotFound())
    .WithName("DeleteOrder")
    .WithSummary("Apaga pedido")
    .Produces(StatusCodes.Status204NoContent)
    .Produces(StatusCodes.Status404NotFound);

app.Run();

static OrderResponse MapToResponse(Order order) => new(order.Id, order.CatalogReferences);

static V1ErrorResponse? ValidateOrderReferences(IReadOnlyList<Guid>? references, ILoggerFactory loggerFactory, HttpContext httpContext, string loggerName)
{
    if (references is null)
    {
        var logger = loggerFactory.CreateLogger(loggerName);
        var correlationId = httpContext.Request.Headers["X-Correlation-Id"].ToString();
        logger.LogWarning("Order request rejected due to invalid catalogReferences. CorrelationId: {CorrelationId}, PayloadCatalogReferences: {PayloadCatalogReferences}", correlationId, "null");

        return new V1ErrorResponse(
            Guid.NewGuid().ToString("N"),
            [new V1Error("CATALOG_REFERENCES_REQUIRED", "catalogReferences must be provided as an array (can be empty)", 0, new Dictionary<string, string> { ["field"] = "CatalogReferences" })]);
    }

    return null;
}

internal sealed record CreateProductRequest(string Name, CatalogDemo.Api.Models.Category Category, decimal Price, int StockQuantity);
internal sealed record ApplyDiscountRequest(decimal Rate);
internal sealed record V1ErrorResponse(string OperationId, IReadOnlyList<V1Error> Errors);
internal sealed record V1Error(string Code, string Message, int Type, IReadOnlyDictionary<string, string>? Properties = null);
