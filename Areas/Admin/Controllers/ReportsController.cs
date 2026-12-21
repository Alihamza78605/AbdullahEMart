using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>
/// Admin reports: overall sales, product-wise sales, order-status
/// breakdown and last-14-days daily sales. Cancelled orders are excluded
/// from sales figures.
/// </summary>
public class ReportsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;

    public ReportsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var salesOrders = _db.Orders.Where(o => o.Status != OrderStatus.Cancelled);

        var totalSales = await salesOrders.SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
        var totalOrders = await salesOrders.CountAsync();

        // Anonymous projection first (EF-translatable), then map to the
        // report row type in memory.
        var productSales = (await _db.OrderItems
            .Where(i => i.Order!.Status != OrderStatus.Cancelled)
            .GroupBy(i => i.ProductName)
            .Select(g => new
            {
                ProductName = g.Key,
                UnitsSold = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
            })
            .ToListAsync())
            .Select(r => new ProductSalesRow(r.ProductName, r.UnitsSold, r.Revenue))
            .OrderByDescending(r => r.Revenue)
            .ToList();

        var statusReport = (await _db.Orders
            .GroupBy(o => o.Status)
            .Select(g => new
            {
                Status = g.Key,
                OrderCount = g.Count(),
                TotalValue = g.Sum(o => o.TotalAmount)
            })
            .ToListAsync())
            .Select(r => new StatusReportRow(r.Status, r.OrderCount, r.TotalValue))
            .ToList();

        // Fill in statuses with zero orders so the report is complete.
        foreach (var status in Enum.GetValues<OrderStatus>())
        {
            if (statusReport.All(r => r.Status != status))
                statusReport.Add(new StatusReportRow(status, 0, 0m));
        }
        statusReport = statusReport.OrderBy(r => r.Status).ToList();

        var since = DateTime.UtcNow.Date.AddDays(-13);
        var daily = (await salesOrders
            .Where(o => o.PlacedAt >= since)
            .GroupBy(o => o.PlacedAt.Date)
            .Select(g => new
            {
                Date = g.Key,
                OrderCount = g.Count(),
                Revenue = g.Sum(o => o.TotalAmount)
            })
            .ToListAsync())
            .Select(r => new DailySalesRow(r.Date, r.OrderCount, r.Revenue))
            .ToList();

        var dailySales = Enumerable.Range(0, 14)
            .Select(offset => since.AddDays(offset))
            .Select(date => daily.FirstOrDefault(d => d.Date == date)
                            ?? new DailySalesRow(date, 0, 0m))
            .ToList();

        return View(new SalesReportViewModel
        {
            TotalSales = totalSales,
            TotalOrders = totalOrders,
            AverageOrderValue = totalOrders == 0 ? 0 : totalSales / totalOrders,
            ProductSales = productSales,
            StatusReport = statusReport,
            DailySales = dailySales
        });
    }
}
