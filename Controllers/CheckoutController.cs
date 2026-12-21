using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.Services;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Controllers;

/// <summary>
/// Checkout with Cash on Delivery. Placing an order runs in a single
/// database transaction: stock is re-validated and decremented, the
/// order + items + payment are created, and the cart is cleared.
/// If anything fails, nothing is saved.
/// </summary>
[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cartService;

    public CheckoutController(ApplicationDbContext db, ICartService cartService)
    {
        _db = db;
        _cartService = cartService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cartService.GetCartWithItemsAsync(UserId);
        if (cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var model = await BuildViewModelAsync(cart);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        var cart = await _cartService.GetCartWithItemsAsync(UserId);
        if (cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var address = model.SelectedAddressId is null
            ? null
            : await _db.Addresses.FirstOrDefaultAsync(
                a => a.Id == model.SelectedAddressId && a.UserId == UserId);

        if (address is null)
        {
            ModelState.AddModelError(nameof(model.SelectedAddressId),
                "Please select one of your delivery addresses.");
            var rebuilt = await BuildViewModelAsync(cart);
            rebuilt.Notes = model.Notes;
            return View(nameof(Index), rebuilt);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Re-validate stock inside the transaction (prevents overselling
        // when two customers check out the last unit at the same time).
        foreach (var item in cart.Items)
        {
            var error = StockService.Validate(
                item.Product!.Name, item.Quantity, item.Product.StockQuantity);
            if (error is not null)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = error + " Please update your cart.";
                return RedirectToAction("Index", "Cart");
            }
        }

        var pricing = PricingService.Calculate(
            cart.Items.Select(i => (i.Product!.Price, i.Quantity)));

        var order = new Order
        {
            OrderNumber = await GenerateUniqueOrderNumberAsync(),
            UserId = UserId,
            AddressId = address.Id,
            DeliveryName = address.RecipientName,
            DeliveryPhone = address.PhoneNumber,
            DeliveryStreet = address.StreetAddress,
            DeliveryCity = address.City,
            DeliveryProvince = address.Province,
            DeliveryPostalCode = address.PostalCode,
            Status = OrderStatus.Pending,
            Subtotal = pricing.Subtotal,
            ShippingFee = pricing.ShippingFee,
            TotalAmount = pricing.Total,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
            Items = cart.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.Product!.Name,
                UnitPrice = i.Product.Price,
                Quantity = i.Quantity
            }).ToList(),
            Payment = new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Pending,
                Amount = pricing.Total
            }
        };

        // Reduce inventory.
        foreach (var item in cart.Items)
            item.Product!.StockQuantity -= item.Quantity;

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cart.Items);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] =
            $"Order {order.OrderNumber} placed successfully. Please keep Rs. {order.TotalAmount:N0} ready for Cash on Delivery.";
        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    private async Task<string> GenerateUniqueOrderNumberAsync()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = OrderNumberGenerator.Generate();
            if (!await _db.Orders.AnyAsync(o => o.OrderNumber == candidate))
                return candidate;
        }
        // Extremely unlikely fallback; the unique index still protects us.
        return OrderNumberGenerator.Generate(DateTime.UtcNow,
            (int)(DateTime.UtcNow.Ticks % 1_000_000));
    }

    private async Task<CheckoutViewModel> BuildViewModelAsync(Cart cart)
    {
        var addresses = await _db.Addresses
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Label)
            .ToListAsync();

        var pricing = PricingService.Calculate(
            cart.Items.Select(i => (i.Product!.Price, i.Quantity)));

        return new CheckoutViewModel
        {
            Items = cart.Items.OrderBy(i => i.Id).ToList(),
            Addresses = addresses,
            SelectedAddressId = addresses.FirstOrDefault(a => a.IsDefault)?.Id
                                ?? addresses.FirstOrDefault()?.Id,
            Subtotal = pricing.Subtotal,
            ShippingFee = pricing.ShippingFee,
            Total = pricing.Total
        };
    }
}
