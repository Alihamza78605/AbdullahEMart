using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AbdullahEMart.Models;

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(220)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 10000000, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    [Range(0.01, 10000000, ErrorMessage = "Compare-at price must be greater than zero.")]
    public decimal? CompareAtPrice { get; set; }

    [Range(0, 100000, ErrorMessage = "Stock cannot be negative.")]
    public int StockQuantity { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    [NotMapped]
    public bool IsInStock => StockQuantity > 0;

    [NotMapped]
    public bool IsLowStock => StockQuantity is > 0 and <= 5;

    [NotMapped]
    public double AverageRating => Reviews.Count == 0 ? 0 : Reviews.Average(r => r.Rating);
}
