using UnifiedCheckout.Api.Application;
using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Tests;

public sealed class PricingInvariantTests
{
    [Fact]
    public async Task WebAndPosChannels_ProduceIdenticalTotals_WithBulkAndCouponDiscounts()
    {
        await using var dbWeb = TestDbFactory.CreateSeededDb();
        await using var dbPos = TestDbFactory.CreateSeededDb();
        var webService = new CheckoutService(dbWeb);
        var posService = new CheckoutService(dbPos);

        var items = new[]
        {
            new CartLineRequest("MRD-FONE-01", 3), // triggers 10% bulk discount
            new CartLineRequest("MRD-GARR-04", 2)
        };

        var webQuote = await webService.CalculateQuoteAsync(
            new QuoteRequest(SalesChannel.Web, "SP-PAULISTA", items, "MERIDIANO10"));

        var posQuote = await posService.CalculateQuoteAsync(
            new QuoteRequest(SalesChannel.Pos, "SP-PAULISTA", items, "MERIDIANO10"));

        Assert.Equal(webQuote.GrossSubtotal, posQuote.GrossSubtotal);
        Assert.Equal(webQuote.ItemDiscountTotal, posQuote.ItemDiscountTotal);
        Assert.Equal(webQuote.CouponDiscountTotal, posQuote.CouponDiscountTotal);
        Assert.Equal(webQuote.FinalTotal, posQuote.FinalTotal);

        var webOrder = await webService.PlaceOrderAsync(
            new CheckoutRequest(SalesChannel.Web, "SP-PAULISTA", items, "MERIDIANO10", CustomerName: "Ana"));
        var posOrder = await posService.PlaceOrderAsync(
            new CheckoutRequest(SalesChannel.Pos, "SP-PAULISTA", items, "MERIDIANO10", OperatorId: "OP-07"));

        Assert.Equal(webOrder.FinalTotal, posOrder.FinalTotal);
        Assert.Equal(webQuote.FinalTotal, webOrder.FinalTotal);
        Assert.True(webOrder.ItemDiscountTotal > 0m);
        Assert.True(webOrder.CouponDiscountTotal > 0m);
    }

    [Fact]
    public void Vip20Coupon_RequiresMinimumSubtotalAfterItemDiscounts()
    {
        var items = new[]
        {
            new PricingEngine.PricedLineInput("MRD-GARR-04", "Garrafa", 89.90m, 2)
        };

        Assert.Throws<ValidationDomainException>(() => PricingEngine.Calculate(items, "VIP20"));
    }
}
