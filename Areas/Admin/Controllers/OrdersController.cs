using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.Services;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>Admin order management: list, details, status updates.</summary>
public class OrdersController : AdminBaseController
{
    private readonly ApplicationDbContext _db;

    public OrdersController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(OrderStatus? status, string? search)
    {
        var query = _db.Orders
            .Include(o => o.User).Include(o => o.Items).Include(o => o.Payment)
            .AsQueryable();

        if (status is not null)
            query = query.Where(o => o.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(o =>
                o.OrderNumber.Contains(search.Trim()) ||
                o.DeliveryName.Contains(search.Trim()));

        ViewBag.Status = status;
        ViewBag.Search = search;
        return View(await query.OrderByDescending(o => o.PlacedAt).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await LoadOrderAsync(id);
        if (order is null) return NotFound();
        return View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var order = await LoadOrderAsync(id);
        if (order is null) return NotFound();

        if (status == order.Status)
            return RedirectToAction(nameof(Details), new { id });

        bool changed;
        if (status == OrderStatus.Cancelled)
        {
            changed = OrderStatusService.CancelAndRestoreStock(order);
        }
        else if (status == OrderStatus.Delivered)
        {
            changed = OrderStatusService.MarkDelivered(order);
        }
        else if (OrderStatusService.CanTransition(order.Status, status))
        {
            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;
            changed = true;
        }
        else
        {
            changed = false;
        }

        if (!changed)
        {
            TempData["Error"] =
                $"Order cannot move from {order.Status} to {status}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Order {order.OrderNumber} is now {status}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<Order?> LoadOrderAsync(int id)
        => _db.Orders
            .Include(o => o.User)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);
}
