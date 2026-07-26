namespace CatalogDemo.Api.Models;

public sealed record PagingResult<T>(int Offset, int Limit, bool HasMore, IReadOnlyList<T> Items);
