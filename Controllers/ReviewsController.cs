using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Controllers;

/// <summary>
/// Product reviews. A customer may review only a product from one of
/// their own delivered orders, and only once per product.
/// </summary>
[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ReviewsController(ApplicationDbContext db) => _db = db;

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please provide a rating, a title and a comment.";
            return RedirectToAction("Details", "Products", new { id = model.ProductId });
        }

        var purchased = await _db.OrderItems.AnyAsync(i =>
            i.ProductId == model.ProductId &&
            i.Order!.UserId == userId &&
            i.Order.Status == OrderStatus.Delivered);

        if (!purchased)
        {
            TempData["Error"] = "You can review only products you have purchased and received.";
            return RedirectToAction("Details", "Products", new { id = model.ProductId });
        }

        if (await _db.Reviews.AnyAsync(r => r.ProductId == model.ProductId && r.UserId == userId))
        {
            TempData["Error"] = "You have already reviewed this product.";
            return RedirectToAction("Details", "Products", new { id = model.ProductId });
        }

        _db.Reviews.Add(new Review
        {
            ProductId = model.ProductId,
            UserId = userId,
            Rating = model.Rating,
            Title = model.Title.Trim(),
            Comment = model.Comment.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you! Your review has been published.";
        return RedirectToAction("Details", "Products", new { id = model.ProductId });
    }
}
