using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Services;

namespace AbdullahEMart.Controllers;

/// <summary>Customer order history, details/tracking and cancellation.</summary>
[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;

    public OrdersController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var orders = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .Where(o => o.UserId == UserId)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order is null) return NotFound();

        if (!OrderStatusService.CustomerCanCancel(order.Status))
        {
            TempData["Error"] =
                "Only pending orders can be cancelled online. Please contact Abdullah E Mart support.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (OrderStatusService.CancelAndRestoreStock(order))
        {
            await _db.SaveChangesAsync();
            TempData["Success"] =
                $"Order {order.OrderNumber} has been cancelled and the items were returned to stock.";
        }
        else
        {
            TempData["Error"] = "This order could not be cancelled.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<Models.Order?> LoadOwnOrderAsync(int id)
        => _db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
}
