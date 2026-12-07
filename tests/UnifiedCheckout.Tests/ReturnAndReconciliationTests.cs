using Microsoft.EntityFrameworkCore;
using UnifiedCheckout.Api.Application;
using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Tests;

public sealed class ReturnAndReconciliationTests
{
    [Fact]
    public async Task ReturnRestoresStoreStock_UpdatesOrderStatus_AndAppearsInReconciliation()
    {
        await using var db = TestDbFactory.CreateSeededDb();
        var service = new CheckoutService(db);

        var order = await service.PlaceOrderAsync(new CheckoutRequest(
            SalesChannel.Pos,
            "BH-SAVASSI",
            [new CartLineRequest("MRD-MOCH-03", 3)],
            OperatorId: "OP-09"));

        var stockAfterSale = (await db.StoreInventories.FirstAsync(
            i => i.StoreId == "BH-SAVASSI" && i.Sku == "MRD-MOCH-03")).AvailableQuantity;
        Assert.Equal(7, stockAfterSale); // 10 - 3

        var partialReturn = await service.ProcessReturnAsync(
            order.Id,
            new ReturnRequest("MRD-MOCH-03", 1, "Tamanho inadequado"));

        Assert.Equal(OrderStatus.PartiallyReturned, partialReturn.Status);
        var stockAfterPartial = (await db.StoreInventories.FirstAsync(
            i => i.StoreId == "BH-SAVASSI" && i.Sku == "MRD-MOCH-03")).AvailableQuantity;
        Assert.Equal(8, stockAfterPartial);

        // Over-return should fail
        await Assert.ThrowsAsync<InvalidReturnException>(() =>
            service.ProcessReturnAsync(order.Id, new ReturnRequest("MRD-MOCH-03", 5, "Excesso")));

        var fullReturn = await service.ProcessReturnAsync(
            order.Id,
            new ReturnRequest("MRD-MOCH-03", 2, "Desistência"));

        Assert.Equal(OrderStatus.Returned, fullReturn.Status);

        var report = await service.GetReconciliationReportAsync();
        Assert.Equal(1, report.TotalOrders);
        Assert.Equal(3, report.TotalReturnedUnits);
        Assert.Contains(report.RecentEvents, e => e.EventType == "RETURN_RECONCILED");
    }
}
