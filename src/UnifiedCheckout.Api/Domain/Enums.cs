namespace UnifiedCheckout.Api.Domain;

/// <summary>
/// Supported sales channels sharing the same commercial domain invariants.
/// </summary>
public enum SalesChannel
{
    Web = 1,
    Pos = 2
}

/// <summary>
/// Lifecycle status of an omnichannel order.
/// </summary>
public enum OrderStatus
{
    Confirmed = 1,
    PartiallyReturned = 2,
    Returned = 3
}
