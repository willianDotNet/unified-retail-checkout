namespace UnifiedCheckout.Api.Domain;

/// <summary>
/// Pure, channel-agnostic pricing and discount engine.
/// Guarantees that Web Storefront and POS Balcao always arrive at identical totals.
/// </summary>
public static class PricingEngine
{
    public const int BulkDiscountThreshold = 3;
    public const decimal BulkDiscountRate = 0.10m;

    public sealed record PricedLineInput(string Sku, string ProductName, decimal UnitPrice, int Quantity);

    public sealed record PricedLineOutput(
        string Sku,
        string ProductName,
        int Quantity,
        decimal UnitPrice,
        decimal LineGross,
        decimal LineDiscount,
        decimal LineTotal,
        string? AppliedRule);

    public sealed record PricingResult(
        IReadOnlyList<PricedLineOutput> Lines,
        decimal GrossSubtotal,
        decimal ItemDiscountTotal,
        decimal CouponDiscountTotal,
        decimal FinalTotal,
        string? AppliedCoupon);

    public static PricingResult Calculate(IEnumerable<PricedLineInput> items, string? couponCode)
    {
        var itemList = items.ToList();
        if (itemList.Count == 0)
        {
            throw new ValidationDomainException("At least one item is required to calculate a quote.");
        }

        var pricedLines = new List<PricedLineOutput>(itemList.Count);
        decimal grossSubtotal = 0m;
        decimal itemDiscountTotal = 0m;

        foreach (var item in itemList)
        {
            if (item.Quantity <= 0)
            {
                throw new ValidationDomainException($"Quantity for SKU '{item.Sku}' must be greater than zero.");
            }

            var lineGross = RoundCurrency(item.UnitPrice * item.Quantity);
            var lineDiscount = 0m;
            string? appliedRule = null;

            if (item.Quantity >= BulkDiscountThreshold)
            {
                lineDiscount = RoundCurrency(lineGross * BulkDiscountRate);
                appliedRule = $"BULK_3_PLUS_{BulkDiscountRate * 100:0}%";
            }

            var lineTotal = lineGross - lineDiscount;
            grossSubtotal += lineGross;
            itemDiscountTotal += lineDiscount;

            pricedLines.Add(new PricedLineOutput(
                item.Sku,
                item.ProductName,
                item.Quantity,
                item.UnitPrice,
                lineGross,
                lineDiscount,
                lineTotal,
                appliedRule));
        }

        var subtotalAfterItemDiscounts = grossSubtotal - itemDiscountTotal;
        var (couponDiscountTotal, appliedCoupon) = CalculateCouponDiscount(subtotalAfterItemDiscounts, couponCode);
        var finalTotal = Math.Max(0m, subtotalAfterItemDiscounts - couponDiscountTotal);

        return new PricingResult(
            pricedLines,
            grossSubtotal,
            itemDiscountTotal,
            couponDiscountTotal,
            finalTotal,
            appliedCoupon);
    }

    private static (decimal Discount, string? AppliedCoupon) CalculateCouponDiscount(
        decimal subtotalAfterItemDiscounts,
        string? rawCoupon)
    {
        if (string.IsNullOrWhiteSpace(rawCoupon))
        {
            return (0m, null);
        }

        var normalized = rawCoupon.Trim().ToUpperInvariant();
        return normalized switch
        {
            "MERIDIANO10" => (RoundCurrency(subtotalAfterItemDiscounts * 0.10m), normalized),
            "BEMVINDO15" => (RoundCurrency(subtotalAfterItemDiscounts * 0.15m), normalized),
            "VIP20" when subtotalAfterItemDiscounts >= 500m =>
                (RoundCurrency(subtotalAfterItemDiscounts * 0.20m), normalized),
            "VIP20" => throw new ValidationDomainException("Coupon 'VIP20' requires a subtotal of at least R$ 500.00."),
            _ => throw new ValidationDomainException($"Coupon '{normalized}' is not valid.")
        };
    }

    private static decimal RoundCurrency(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
