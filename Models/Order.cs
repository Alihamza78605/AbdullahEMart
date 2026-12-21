using System.ComponentModel.DataAnnotations;

namespace AbdullahEMart.Models;

public class Order
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    /// <summary>The address chosen at checkout (kept for reference; the
    /// delivery snapshot below is what is shown historically).</summary>
    public int? AddressId { get; set; }
    public Address? Address { get; set; }

    // Delivery snapshot: copied at checkout so later address edits do not
    // rewrite the history of an already placed order.
    [Required, MaxLength(100)] public string DeliveryName { get; set; } = string.Empty;
    [Required, MaxLength(30)] public string DeliveryPhone { get; set; } = string.Empty;
    [Required, MaxLength(250)] public string DeliveryStreet { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string DeliveryCity { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string DeliveryProvince { get; set; } = string.Empty;
    [MaxLength(20)] public string? DeliveryPostalCode { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    /// <summary>Guards against restoring stock twice if an order is
    /// cancelled more than once (double-click, admin + customer race).</summary>
    public bool StockRestored { get; set; }

    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }
}

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    /// <summary>Snapshot of the product name/price at purchase time.</summary>
    [Required, MaxLength(200)]
    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}
