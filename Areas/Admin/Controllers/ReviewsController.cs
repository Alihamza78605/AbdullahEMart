using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>Admin review moderation.</summary>
public class ReviewsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;

    public ReviewsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var reviews = await _db.Reviews
            .Include(r => r.Product)
            .Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return View(reviews);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review is null) return NotFound();

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Review deleted.";
        return RedirectToAction(nameof(Index));
    }
}
