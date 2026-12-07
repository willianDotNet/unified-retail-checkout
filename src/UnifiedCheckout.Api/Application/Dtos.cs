using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Api.Application;

public sealed record StoreDto(string Id, string Name, string City, bool SupportsWebPickup, bool SupportsPos);

public sealed record CatalogItemDto(
    string Sku,
    string Name,
    string Category,
    decimal UnitPrice,
    string StoreId,
    int AvailableQuantity,
    bool WebEnabled,
    bool PosEnabled,
    int Version);

public sealed record CartLineRequest(string Sku, int Quantity);

public sealed record QuoteRequest(
    SalesChannel Channel,
    string StoreId,
    IReadOnlyList<CartLineRequest> Items,
    string? CouponCode = null);

public sealed record QuoteLineDto(
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineGross,
    decimal LineDiscount,
    decimal LineTotal,
    string? AppliedRule,
    int AvailableQuantity);

public sealed record QuoteResponse(
    SalesChannel Channel,
    string StoreId,
    IReadOnlyList<QuoteLineDto> Lines,
    decimal GrossSubtotal,
    decimal ItemDiscountTotal,
    decimal CouponDiscountTotal,
    decimal FinalTotal,
    string? AppliedCoupon);

public sealed record CheckoutRequest(
    SalesChannel Channel,
    string StoreId,
    IReadOnlyList<CartLineRequest> Items,
    string? CouponCode = null,
    string? OperatorId = null,
    string? CustomerName = null);

public sealed record OrderItemDto(
    string Sku,
    string ProductName,
    int Quantity,
    int ReturnedQuantity,
    decimal UnitPrice,
    decimal LineDiscount,
    decimal LineTotal);

public sealed record ReturnRecordDto(
    Guid Id,
    string Sku,
    int Quantity,
    decimal RefundAmount,
    string Reason,
    DateTimeOffset CreatedAt);

public sealed record OrderResponse(
    Guid Id,
    string OrderNumber,
    SalesChannel Channel,
    string StoreId,
    string? OperatorId,
    string? CustomerName,
    string? CouponCode,
    decimal GrossSubtotal,
    decimal ItemDiscountTotal,
    decimal CouponDiscountTotal,
    decimal FinalTotal,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<ReturnRecordDto> Returns);

public sealed record ReturnRequest(string Sku, int Quantity, string Reason);

public sealed record ChannelSummaryDto(SalesChannel Channel, int OrderCount, decimal TotalRevenue);

public sealed record ReconciliationLogDto(
    int Id,
    string StoreId,
    string Sku,
    SalesChannel Channel,
    string EventType,
    string Details,
    DateTimeOffset OccurredAt);

public sealed record ReconciliationReportDto(
    int TotalOrders,
    decimal TotalRevenue,
    int TotalReturnedUnits,
    int ConcurrencyConflicts,
    IReadOnlyList<ChannelSummaryDto> ByChannel,
    IReadOnlyList<ReconciliationLogDto> RecentEvents);
