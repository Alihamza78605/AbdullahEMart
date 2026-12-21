namespace AbdullahEMart.Services;

/// <summary>Pure stock-validation rules (oversell prevention).</summary>
public static class StockService
{
    /// <returns>null when the request can be fulfilled, otherwise a
    /// customer-friendly error message.</returns>
    public static string? Validate(string productName, int requestedQuantity, int availableStock)
    {
        if (requestedQuantity <= 0)
            return "Quantity must be at least 1.";
        if (availableStock <= 0)
            return $"'{productName}' is out of stock.";
        if (requestedQuantity > availableStock)
            return $"Only {availableStock} unit(s) of '{productName}' are available.";
        return null;
    }

    public static bool CanFulfill(int requestedQuantity, int availableStock)
        => requestedQuantity > 0 && requestedQuantity <= availableStock;
}
