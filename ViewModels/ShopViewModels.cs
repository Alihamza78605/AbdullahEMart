using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using AbdullahEMart.Models;

namespace AbdullahEMart.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = Array.Empty<Product>();
    public IReadOnlyList<Product> LatestProducts { get; set; } = Array.Empty<Product>();
}

public class ProductListViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();
    public string? Search { get; set; }
    public string? CategorySlug { get; set; }
    public string Sort { get; set; } = "newest";
    public bool InStockOnly { get; set; }
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public IReadOnlyList<Product> RelatedProducts { get; set; } = Array.Empty<Product>();
    public bool CanReview { get; set; }
    public bool AlreadyReviewed { get; set; }
    public ReviewViewModel ReviewForm { get; set; } = new();
}

public class ReviewViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Please select a rating between 1 and 5.")]
    public int Rating { get; set; } = 5;

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Comment { get; set; } = string.Empty;
}

public class CartViewModel
{
    public IReadOnlyList<CartItem> Items { get; set; } = Array.Empty<CartItem>();
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
}

public class CheckoutViewModel
{
    public IReadOnlyList<CartItem> Items { get; set; } = Array.Empty<CartItem>();
    public IReadOnlyList<Address> Addresses { get; set; } = Array.Empty<Address>();

    [Required(ErrorMessage = "Please select a delivery address.")]
    [Display(Name = "Delivery address")]
    public int? SelectedAddressId { get; set; }

    [StringLength(500), Display(Name = "Order notes (optional)")]
    public string? Notes { get; set; }

    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
}
