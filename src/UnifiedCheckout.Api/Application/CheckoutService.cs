using Microsoft.EntityFrameworkCore;
using UnifiedCheckout.Api.Domain;
using UnifiedCheckout.Api.Infrastructure;

namespace UnifiedCheckout.Api.Application;

/// <summary>
/// Central application service enforcing shared pricing, discount, stock reservation,
/// return, and reconciliation invariants across Web and POS channels.
/// </summary>
public sealed class CheckoutService(CheckoutDbContext db)
{
    public async Task<IReadOnlyList<StoreDto>> GetStoresAsync(CancellationToken ct = default)
    {
        return await db.Stores
            .OrderBy(s => s.Id)
            .Select(s => new StoreDto(s.Id, s.Name, s.City, s.SupportsWebPickup, s.SupportsPos))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CatalogItemDto>> GetCatalogAsync(
        string storeId,
        SalesChannel? channel = null,
        CancellationToken ct = default)
    {
        var storeExists = await db.Stores.AnyAsync(s => s.Id == storeId, ct);
        if (!storeExists)
        {
            throw new EntityNotFoundException("Store", storeId);
        }

        var query = db.StoreInventories
            .Include(i => i.Product)
            .Where(i => i.StoreId == storeId);

        if (channel == SalesChannel.Web)
        {
            query = query.Where(i => i.WebEnabled);
        }
        else if (channel == SalesChannel.Pos)
        {
            query = query.Where(i => i.PosEnabled);
        }

        return await query
            .OrderBy(i => i.Sku)
            .Select(i => new CatalogItemDto(
                i.Sku,
                i.Product!.Name,
                i.Product.Category,
                i.Product.UnitPrice,
                i.StoreId,
                i.AvailableQuantity,
                i.WebEnabled,
                i.PosEnabled,
                i.Version))
            .ToListAsync(ct);
    }

    public async Task<QuoteResponse> CalculateQuoteAsync(QuoteRequest request, CancellationToken ct = default)
    {
        var consolidated = ConsolidateLines(request.Items);
        var inventories = await LoadAndValidateInventoriesAsync(request.StoreId, request.Channel, consolidated, ct);

        var pricingInput = consolidated.Select(line =>
        {
            var inv = inventories[line.Sku];
            return new PricingEngine.PricedLineInput(
                line.Sku,
                inv.Product!.Name,
                inv.Product.UnitPrice,
                line.Quantity);
        });

        var result = PricingEngine.Calculate(pricingInput, request.CouponCode);

        var lines = result.Lines.Select(l => new QuoteLineDto(
            l.Sku,
            l.ProductName,
            l.Quantity,
            l.UnitPrice,
            l.LineGross,
            l.LineDiscount,
            l.LineTotal,
            l.AppliedRule,
            inventories[l.Sku].AvailableQuantity)).ToList();

        return new QuoteResponse(
            request.Channel,
            request.StoreId,
            lines,
            result.GrossSubtotal,
            result.ItemDiscountTotal,
            result.CouponDiscountTotal,
            result.FinalTotal,
            result.AppliedCoupon);
    }

    public async Task<OrderResponse> PlaceOrderAsync(CheckoutRequest request, CancellationToken ct = default)
    {
        if (request.Channel == SalesChannel.Pos && string.IsNullOrWhiteSpace(request.OperatorId))
        {
            throw new ValidationDomainException("POS checkout requires an OperatorId.");
        }

        var consolidated = ConsolidateLines(request.Items);
        var inventories = await LoadAndValidateInventoriesAsync(request.StoreId, request.Channel, consolidated, ct);

        var pricingInput = consolidated.Select(line =>
        {
            var inv = inventories[line.Sku];
            return new PricingEngine.PricedLineInput(
                line.Sku,
                inv.Product!.Name,
                inv.Product.UnitPrice,
                line.Quantity);
        });

        var pricing = PricingEngine.Calculate(pricingInput, request.CouponCode);

        foreach (var line in consolidated)
        {
            inventories[line.Sku].CommitSale(line.Quantity, request.Channel);
        }

        var order = new Order
        {
            OrderNumber = $"MRD-{DateTimeOffset.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            Channel = request.Channel,
            StoreId = request.StoreId,
            OperatorId = request.OperatorId,
            CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Consumidor Final" : request.CustomerName.Trim(),
            CouponCode = pricing.AppliedCoupon,
            GrossSubtotal = pricing.GrossSubtotal,
            ItemDiscountTotal = pricing.ItemDiscountTotal,
            CouponDiscountTotal = pricing.CouponDiscountTotal,
            FinalTotal = pricing.FinalTotal,
            Status = OrderStatus.Confirmed,
            Items = pricing.Lines.Select(l => new OrderItem
            {
                Sku = l.Sku,
                ProductName = l.ProductName,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                LineDiscount = l.LineDiscount,
                LineTotal = l.LineTotal
            }).ToList()
        };

        db.Orders.Add(order);
        db.ReconciliationLogs.Add(new ReconciliationLog
        {
            StoreId = request.StoreId,
            Sku = string.Join(",", consolidated.Select(x => x.Sku)),
            Channel = request.Channel,
            EventType = "ORDER_CONFIRMED",
            Details = $"Order {order.OrderNumber} confirmed via {request.Channel} for R$ {order.FinalTotal:F2}."
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            db.ChangeTracker.Clear();
            db.ReconciliationLogs.Add(new ReconciliationLog
            {
                StoreId = request.StoreId,
                Sku = string.Join(",", consolidated.Select(x => x.Sku)),
                Channel = request.Channel,
                EventType = "CONCURRENCY_CONFLICT",
                Details = $"Concurrent stock modification detected on channel {request.Channel} at store {request.StoreId}."
            });
            await db.SaveChangesAsync(ct);

            throw new ConcurrencyConflictException(
                $"Concurrent stock update detected at store '{request.StoreId}'. Please refresh availability and retry. ({ex.Message})");
        }

        return MapOrder(order);
    }

    public async Task<IReadOnlyList<OrderResponse>> GetOrdersAsync(CancellationToken ct = default)
    {
        var orders = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.Returns)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);

        return orders.Select(MapOrder).ToList();
    }

    public async Task<OrderResponse> GetOrderByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.Returns)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order is null)
        {
            throw new EntityNotFoundException("Order", id.ToString());
        }

        return MapOrder(order);
    }

    public async Task<OrderResponse> ProcessReturnAsync(Guid orderId, ReturnRequest request, CancellationToken ct = default)
    {
        if (request.Quantity <= 0)
        {
            throw new InvalidReturnException("Return quantity must be greater than zero.");
        }

        var order = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.Returns)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null)
        {
            throw new EntityNotFoundException("Order", orderId.ToString());
        }

        var item = order.Items.FirstOrDefault(i => i.Sku == request.Sku);
        if (item is null)
        {
            throw new InvalidReturnException($"SKU '{request.Sku}' does not belong to order '{order.OrderNumber}'.");
        }

        var remaining = item.Quantity - item.ReturnedQuantity;
        if (request.Quantity > remaining)
        {
            throw new InvalidReturnException(
                $"Cannot return {request.Quantity} units of '{request.Sku}'. Only {remaining} returnable unit(s) remain.");
        }

        var inventory = await db.StoreInventories
            .FirstOrDefaultAsync(i => i.StoreId == order.StoreId && i.Sku == request.Sku, ct);

        if (inventory is null)
        {
            throw new EntityNotFoundException("StoreInventory", $"{order.StoreId}/{request.Sku}");
        }

        inventory.RestoreStock(request.Quantity);
        item.ReturnedQuantity += request.Quantity;

        var proportionalUnitNet = item.LineTotal / item.Quantity;
        var refundAmount = Math.Round(proportionalUnitNet * request.Quantity, 2, MidpointRounding.AwayFromZero);

        var returnRecord = new ReturnRecord
        {
            OrderId = order.Id,
            Sku = request.Sku,
            Quantity = request.Quantity,
            RefundAmount = refundAmount,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Devolução simulada" : request.Reason.Trim()
        };

        db.ReturnRecords.Add(returnRecord);

        order.Status = order.Items.All(i => i.ReturnedQuantity == i.Quantity)
            ? OrderStatus.Returned
            : OrderStatus.PartiallyReturned;

        db.ReconciliationLogs.Add(new ReconciliationLog
        {
            StoreId = order.StoreId,
            Sku = request.Sku,
            Channel = order.Channel,
            EventType = "RETURN_RECONCILED",
            Details = $"Returned {request.Quantity}x {request.Sku} from {order.OrderNumber}; stock restored to {inventory.AvailableQuantity}."
        });

        await db.SaveChangesAsync(ct);
        return MapOrder(order);
    }

    public async Task<ReconciliationReportDto> GetReconciliationReportAsync(CancellationToken ct = default)
    {
        var orders = await db.Orders.Include(o => o.Returns).ToListAsync(ct);
        var logs = await db.ReconciliationLogs
            .OrderByDescending(l => l.OccurredAt)
            .Take(25)
            .ToListAsync(ct);

        var byChannel = Enum.GetValues<SalesChannel>()
            .Select(ch =>
            {
                var chOrders = orders.Where(o => o.Channel == ch).ToList();
                var revenue = chOrders.Sum(o => o.FinalTotal - o.Returns.Sum(r => r.RefundAmount));
                return new ChannelSummaryDto(ch, chOrders.Count, revenue);
            })
            .ToList();

        var conflictCount = await db.ReconciliationLogs.CountAsync(l => l.EventType == "CONCURRENCY_CONFLICT", ct);

        return new ReconciliationReportDto(
            orders.Count,
            byChannel.Sum(c => c.TotalRevenue),
            orders.Sum(o => o.Returns.Sum(r => r.Quantity)),
            conflictCount,
            byChannel,
            logs.Select(l => new ReconciliationLogDto(
                l.Id, l.StoreId, l.Sku, l.Channel, l.EventType, l.Details, l.OccurredAt)).ToList());
    }

    private static List<CartLineRequest> ConsolidateLines(IReadOnlyList<CartLineRequest> items)
    {
        if (items.Count == 0)
        {
            throw new ValidationDomainException("Cart must contain at least one item.");
        }

        return items
            .GroupBy(i => i.Sku.Trim().ToUpperInvariant())
            .Select(g => new CartLineRequest(g.Key, g.Sum(x => x.Quantity)))
            .ToList();
    }

    private async Task<Dictionary<string, StoreInventory>> LoadAndValidateInventoriesAsync(
        string storeId,
        SalesChannel channel,
        IReadOnlyList<CartLineRequest> lines,
        CancellationToken ct)
    {
        var storeExists = await db.Stores.AnyAsync(s => s.Id == storeId, ct);
        if (!storeExists)
        {
            throw new EntityNotFoundException("Store", storeId);
        }

        var skus = lines.Select(l => l.Sku).ToList();
        var inventories = await db.StoreInventories
            .Include(i => i.Product)
            .Where(i => i.StoreId == storeId && skus.Contains(i.Sku))
            .ToDictionaryAsync(i => i.Sku, ct);

        foreach (var line in lines)
        {
            if (!inventories.TryGetValue(line.Sku, out var inv))
            {
                throw new EntityNotFoundException("StoreInventory", $"{storeId}/{line.Sku}");
            }

            if (!inv.IsEnabledFor(channel))
            {
                throw new ChannelUnavailableException(line.Sku, storeId, channel);
            }

            if (line.Quantity <= 0)
            {
                throw new ValidationDomainException($"Quantity for SKU '{line.Sku}' must be positive.");
            }

            if (inv.AvailableQuantity < line.Quantity)
            {
                throw new InsufficientStockException(line.Sku, storeId, line.Quantity, inv.AvailableQuantity);
            }
        }

        return inventories;
    }

    private static OrderResponse MapOrder(Order o) => new(
        o.Id,
        o.OrderNumber,
        o.Channel,
        o.StoreId,
        o.OperatorId,
        o.CustomerName,
        o.CouponCode,
        o.GrossSubtotal,
        o.ItemDiscountTotal,
        o.CouponDiscountTotal,
        o.FinalTotal,
        o.Status,
        o.CreatedAt,
        o.Items.Select(i => new OrderItemDto(
            i.Sku, i.ProductName, i.Quantity, i.ReturnedQuantity, i.UnitPrice, i.LineDiscount, i.LineTotal)).ToList(),
        o.Returns.Select(r => new ReturnRecordDto(
            r.Id, r.Sku, r.Quantity, r.RefundAmount, r.Reason, r.CreatedAt)).ToList());
}
