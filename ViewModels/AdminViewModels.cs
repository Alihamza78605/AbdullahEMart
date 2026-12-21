using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using AbdullahEMart.Models;

namespace AbdullahEMart.ViewModels;

public class DashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalSales { get; set; }
    public int PendingOrders { get; set; }
    public int LowStockProducts { get; set; }
    public IReadOnlyList<Order> RecentOrders { get; set; } = Array.Empty<Order>();
    public IReadOnlyList<Product> LowStock { get; set; } = Array.Empty<Product>();
}

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, Range(0.01, 10000000, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    [Range(0.01, 10000000, ErrorMessage = "Compare-at price must be greater than zero."),
     Display(Name = "Compare-at price (optional)")]
    public decimal? CompareAtPrice { get; set; }

    [Required, Range(0, 100000, ErrorMessage = "Stock cannot be negative."),
     Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    [Required, Display(Name = "Category")]
    public int CategoryId { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }

    public string? CurrentImageUrl { get; set; }

    [Display(Name = "Product image (JPG/PNG/WEBP/SVG, max 3 MB)")]
    public IFormFile? Image { get; set; }

    public IEnumerable<SelectListItem> CategoryOptions { get; set; } = Array.Empty<SelectListItem>();
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CustomerListItemViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
}

public class SalesReportViewModel
{
    public decimal TotalSales { get; set; }
    public int TotalOrders { get; set; }
    public decimal AverageOrderValue { get; set; }
    public IReadOnlyList<ProductSalesRow> ProductSales { get; set; } = Array.Empty<ProductSalesRow>();
    public IReadOnlyList<StatusReportRow> StatusReport { get; set; } = Array.Empty<StatusReportRow>();
    public IReadOnlyList<DailySalesRow> DailySales { get; set; } = Array.Empty<DailySalesRow>();
}

public record ProductSalesRow(string ProductName, int UnitsSold, decimal Revenue);
public record StatusReportRow(OrderStatus Status, int OrderCount, decimal TotalValue);
public record DailySalesRow(DateTime Date, int OrderCount, decimal Revenue);
