namespace ProductApi.Domain.Entities;

/// <summary>
/// Represents a sellable product. This is the aggregate root for the Product/Item relationship.
/// </summary>
public class Product
{
    public int Id { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; }

    public string? ModifiedBy { get; set; }

    public DateTime? ModifiedOn { get; set; }

    /// <summary>
    /// Soft-delete flag. Deleted products are excluded from normal queries
    /// but retained for audit purposes.
    /// </summary>
    public bool IsDeleted { get; set; }

    public ICollection<Item> Items { get; set; } = new List<Item>();
}
