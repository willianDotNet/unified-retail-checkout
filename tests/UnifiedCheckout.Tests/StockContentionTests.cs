using Microsoft.EntityFrameworkCore;
using UnifiedCheckout.Api.Application;
using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Tests;

public sealed class StockContentionTests
{
    [Fact]
    public async Task WebAndPosShareSameStoreStock_SecondChannelFailsWhenDepleted()
    {
        await using var db = TestDbFactory.CreateSeededDb();
        var service = new CheckoutService(db);

        // SP-PAULISTA has 8 units of MRD-TECL-02
        await service.PlaceOrderAsync(new CheckoutRequest(
            SalesChannel.Pos,
            "SP-PAULISTA",
            [new CartLineRequest("MRD-TECL-02", 6)],
            OperatorId: "OP-01"));

        // Web tries to buy 4 remaining (only 2 left)
        await Assert.ThrowsAsync<InsufficientStockException>(() =>
            service.PlaceOrderAsync(new CheckoutRequest(
                SalesChannel.Web,
                "SP-PAULISTA",
                [new CartLineRequest("MRD-TECL-02", 4)],
                CustomerName: "Carlos")));

        // Web can buy the remaining 2
        var webOrder = await service.PlaceOrderAsync(new CheckoutRequest(
            SalesChannel.Web,
            "SP-PAULISTA",
            [new CartLineRequest("MRD-TECL-02", 2)],
            CustomerName: "Carlos"));

        Assert.Equal(OrderStatus.Confirmed, webOrder.Status);

        var inv = await db.StoreInventories.FirstAsync(i => i.StoreId == "SP-PAULISTA" && i.Sku == "MRD-TECL-02");
        Assert.Equal(0, inv.AvailableQuantity);
    }

    [Fact]
    public async Task ChannelDisabledSku_IsRejectedOnDisallowedChannel()
    {
        await using var db = TestDbFactory.CreateSeededDb();
        var service = new CheckoutService(db);

        // MRD-LAMP-05 at SP-PAULISTA is PosEnabled = true, WebEnabled = false
        await Assert.ThrowsAsync<ChannelUnavailableException>(() =>
            service.PlaceOrderAsync(new CheckoutRequest(
                SalesChannel.Web,
                "SP-PAULISTA",
                [new CartLineRequest("MRD-LAMP-05", 1)])));

        // Same SKU succeeds on POS
        var posOrder = await service.PlaceOrderAsync(new CheckoutRequest(
            SalesChannel.Pos,
            "SP-PAULISTA",
            [new CartLineRequest("MRD-LAMP-05", 1)],
            OperatorId: "OP-02"));

        Assert.Equal(OrderStatus.Confirmed, posOrder.Status);
    }

    [Fact]
    public async Task ConcurrentModificationWithSameDb_ThrowsConcurrencyConflictException()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using var db1 = TestDbFactory.CreateSeededDb(dbName);
        await using var db2 = TestDbFactory.CreateSeededDb(dbName);

        var inv1 = await db1.StoreInventories.FirstAsync(i => i.StoreId == "BH-SAVASSI" && i.Sku == "MRD-FONE-01");
        var inv2 = await db2.StoreInventories.FirstAsync(i => i.StoreId == "BH-SAVASSI" && i.Sku == "MRD-FONE-01");

        inv1.CommitSale(2, SalesChannel.Web);
        await db1.SaveChangesAsync();

        inv2.CommitSale(2, SalesChannel.Pos);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }
}
