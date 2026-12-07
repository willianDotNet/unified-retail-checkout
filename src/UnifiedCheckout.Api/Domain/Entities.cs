using System.ComponentModel.DataAnnotations;

namespace UnifiedCheckout.Api.Domain;

/// <summary>
/// Physical store or fulfillment center in the Rede Meridiano network.
/// </summary>
public sealed class Store
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool SupportsWebPickup { get; set; }
    public bool SupportsPos { get; set; }
}

/// <summary>
/// Shared catalog product with a single canonical base price across all channels.
/// </summary>
public sealed class Product
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
}

/// <summary>
/// Per-store, per-SKU stock and channel availability with optimistic concurrency control.
/// </summary>
public sealed class StoreInventory
{
    public int Id { get; set; }
    public string StoreId { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int AvailableQuantity { get; set; }
    public bool WebEnabled { get; set; }
    public bool PosEnabled { get; set; }

    [ConcurrencyCheck]
    public int Version { get; set; } = 1;

    public Store? Store { get; set; }
    public Product? Product { get; set; }

    public bool IsEnabledFor(SalesChannel channel) => channel switch
    {
        SalesChannel.Web => WebEnabled,
        SalesChannel.Pos => PosEnabled,
        _ => false
    };

    public void CommitSale(int quantity, SalesChannel channel)
    {
        if (!IsEnabledFor(channel))
        {
            throw new ChannelUnavailableException(Sku, StoreId, channel);
        }

        if (quantity <= 0)
        {
            throw new ValidationDomainException($"Quantity for SKU '{Sku}' must be positive.");
        }

        if (AvailableQuantity < quantity)
        {
            throw new InsufficientStockException(Sku, StoreId, quantity, AvailableQuantity);
        }

        AvailableQuantity -= quantity;
        Version++;
    }

    public void RestoreStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Return quantity must be positive.");
        }

        AvailableQuantity += quantity;
        Version++;
    }
}

/// <summary>
/// Omnichannel order persisted with the exact pricing breakdown computed by PricingEngine.
/// </summary>
public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OrderNumber { get; set; } = string.Empty;
    public SalesChannel Channel { get; set; }
    public string StoreId { get; set; } = string.Empty;
    public string? OperatorId { get; set; }
    public string? CustomerName { get; set; }
    public string? CouponCode { get; set; }
    public decimal GrossSubtotal { get; set; }
    public decimal ItemDiscountTotal { get; set; }
    public decimal CouponDiscountTotal { get; set; }
    public decimal FinalTotal { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Confirmed;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<OrderItem> Items { get; set; } = [];
    public List<ReturnRecord> Returns { get; set; } = [];
}

/// <summary>
/// Line item belonging to an omnichannel order.
/// </summary>
public sealed class OrderItem
{
    public int Id { get; set; }
    public Guid OrderId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ReturnedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineDiscount { get; set; }
    public decimal LineTotal { get; set; }
}

/// <summary>
/// Simulated return event restoring inventory to the originating store.
/// </summary>
public sealed class ReturnRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal RefundAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Audit log of concurrency conflicts or reconciliation events across channels.
/// </summary>
public sealed class ReconciliationLog
{
    public int Id { get; set; }
    public string StoreId { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public SalesChannel Channel { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
