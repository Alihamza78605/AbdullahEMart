using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Controllers;

/// <summary>Public storefront: browse, search, filter, sort, details.</summary>
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ProductsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(
        string? search, string? category, string sort = "newest", bool inStockOnly = false)
    {
        var query = _db.Products
            .Include(p => p.Category).Include(p => p.Reviews)
            .Where(p => p.IsActive && p.Category!.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search.Trim()));

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category!.Slug == category);

        if (inStockOnly)
            query = query.Where(p => p.StockQuantity > 0);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var model = new ProductListViewModel
        {
            Products = await query.ToListAsync(),
            Categories = await _db.Categories
                .Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(),
            Search = search,
            CategorySlug = category,
            Sort = sort,
            InStockOnly = inStockOnly
        };
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Reviews).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

        if (product is null) return NotFound();

        product.Reviews = product.Reviews.OrderByDescending(r => r.CreatedAt).ToList();

        var model = new ProductDetailsViewModel
        {
            Product = product,
            RelatedProducts = await _db.Products
                .Include(p => p.Category).Include(p => p.Reviews)
                .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
                .Take(4)
                .ToListAsync(),
            ReviewForm = new ReviewViewModel { ProductId = product.Id }
        };

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
        {
            model.AlreadyReviewed = product.Reviews.Any(r => r.UserId == userId);
            // Only customers who actually received the product may review it.
            model.CanReview = !model.AlreadyReviewed && await _db.OrderItems.AnyAsync(i =>
                i.ProductId == product.Id &&
                i.Order!.UserId == userId &&
                i.Order.Status == OrderStatus.Delivered);
        }

        return View(model);
    }
}
