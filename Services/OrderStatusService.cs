using AbdullahEMart.Models;

namespace AbdullahEMart.Services;

/// <summary>
/// Order life-cycle rules: which status transitions are allowed, and
/// cancellation with exactly-once stock restoration.
/// </summary>
public static class OrderStatusService
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        [OrderStatus.Pending] = new[] { OrderStatus.Confirmed, OrderStatus.Cancelled },
        [OrderStatus.Confirmed] = new[] { OrderStatus.Processing, OrderStatus.Cancelled },
        [OrderStatus.Processing] = new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
        [OrderStatus.Shipped] = new[] { OrderStatus.Delivered },
        [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to)
        => Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus from)
        => Allowed.TryGetValue(from, out var next) ? next : Array.Empty<OrderStatus>();

    /// <summary>Customers may cancel only while the order is still Pending.</summary>
    public static bool CustomerCanCancel(OrderStatus status) => status == OrderStatus.Pending;

    /// <summary>
    /// Cancels the order and returns its items to stock exactly once.
    /// Returns false (and changes nothing) if the order cannot be cancelled
    /// or was already cancelled, which prevents double stock restoration.
    /// The caller is responsible for saving changes.
    /// </summary>
    public static bool CancelAndRestoreStock(Order order)
    {
        if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled)
            return false;
        if (!CanTransition(order.Status, OrderStatus.Cancelled))
            return false;

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;

        if (!order.StockRestored)
        {
            foreach (var item in order.Items)
            {
                if (item.Product is not null)
                    item.Product.StockQuantity += item.Quantity;
            }
            order.StockRestored = true;
        }

        if (order.Payment is not null && order.Payment.Status == PaymentStatus.Pending)
            order.Payment.Status = PaymentStatus.Failed;

        return true;
    }

    /// <summary>Marks an order delivered; Cash on Delivery is then Paid.</summary>
    public static bool MarkDelivered(Order order)
    {
        if (!CanTransition(order.Status, OrderStatus.Delivered))
            return false;

        order.Status = OrderStatus.Delivered;
        order.UpdatedAt = DateTime.UtcNow;

        if (order.Payment is not null)
        {
            order.Payment.Status = PaymentStatus.Paid;
            order.Payment.PaidAt = DateTime.UtcNow;
        }
        return true;
    }
}
