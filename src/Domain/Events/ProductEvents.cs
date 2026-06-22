namespace ProductApi.Domain.Events;

/// <summary>
/// Marker interface for domain events. Kept simple (no MediatR dependency)
/// since this project doesn't currently need cross-cutting event handlers,
/// but the seam is here for future use (e.g. publishing to a message bus).
/// </summary>
public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}

public class ProductCreatedEvent : IDomainEvent
{
    public int ProductId { get; }
    public DateTime OccurredOn { get; } = DateTime.UtcNow;

    public ProductCreatedEvent(int productId)
    {
        ProductId = productId;
    }
}

public class ProductDeletedEvent : IDomainEvent
{
    public int ProductId { get; }
    public DateTime OccurredOn { get; } = DateTime.UtcNow;

    public ProductDeletedEvent(int productId)
    {
        ProductId = productId;
    }
}
