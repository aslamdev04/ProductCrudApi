namespace ProductApi.Application.DTOs;

/// <summary>
/// Response shape for a Product, including its items.
/// </summary>
public class ProductDto
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedOn { get; set; }
    public List<ItemDto> Items { get; set; } = new();
}

/// <summary>
/// Payload for creating a new Product.
/// </summary>
public class CreateProductDto
{
    public string ProductName { get; set; } = string.Empty;
}

/// <summary>
/// Payload for updating an existing Product. Full replace semantics (PUT).
/// </summary>
public class UpdateProductDto
{
    public string ProductName { get; set; } = string.Empty;
}

/// <summary>
/// Wraps a paginated collection response with metadata, used for all
/// collection-returning endpoints per the performance considerations in the spec.
/// </summary>
public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

/// <summary>
/// Query parameters for listing products with pagination and optional search.
/// </summary>
public class ProductQueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    public int PageNumber { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }

    /// <summary>Optional case-insensitive filter on ProductName.</summary>
    public string? Search { get; set; }
}
