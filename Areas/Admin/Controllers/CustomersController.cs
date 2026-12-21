using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>Admin customer list and details.</summary>
public class CustomersController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomersController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await _userManager.GetUsersInRoleAsync(DbInitializer.CustomerRole);

        var orderStats = await _db.Orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .GroupBy(o => o.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count(), Total = g.Sum(o => o.TotalAmount) })
            .ToDictionaryAsync(x => x.UserId);

        var model = customers
            .OrderBy(c => c.FullName)
            .Select(c => new CustomerListItemViewModel
            {
                User = c,
                OrderCount = orderStats.TryGetValue(c.Id, out var s) ? s.Count : 0,
                TotalSpent = orderStats.TryGetValue(c.Id, out var s2) ? s2.Total : 0m
            })
            .ToList();

        return View(model);
    }

    public async Task<IActionResult> Details(string id)
    {
        var customer = await _userManager.FindByIdAsync(id);
        if (customer is null) return NotFound();

        customer.CustomerProfile = await _db.CustomerProfiles
            .FirstOrDefaultAsync(p => p.UserId == id);
        customer.Addresses = await _db.Addresses
            .Where(a => a.UserId == id).ToListAsync();
        customer.Orders = await _db.Orders
            .Include(o => o.Items)
            .Where(o => o.UserId == id)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync();

        return View(customer);
    }
}
