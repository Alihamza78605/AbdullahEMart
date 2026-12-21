namespace AbdullahEMart.Services;

public record PriceBreakdown(decimal Subtotal, decimal ShippingFee, decimal Total);

/// <summary>
/// Pure cart/order pricing rules. Kept free of database access so the
/// rules can be unit tested directly.
/// Shipping: free on orders of Rs. 10,000 or more, otherwise Rs. 350.
/// </summary>
public static class PricingService
{
    public const decimal FreeShippingThreshold = 10000m;
    public const decimal StandardShippingFee = 350m;

    public static decimal ShippingFeeFor(decimal subtotal)
    {
        if (subtotal <= 0) return 0m;
        return subtotal >= FreeShippingThreshold ? 0m : StandardShippingFee;
    }

    public static PriceBreakdown Calculate(IEnumerable<(decimal UnitPrice, int Quantity)> lines)
    {
        var subtotal = lines.Sum(l => l.UnitPrice * l.Quantity);
        var shipping = ShippingFeeFor(subtotal);
        return new PriceBreakdown(subtotal, shipping, subtotal + shipping);
    }
}
