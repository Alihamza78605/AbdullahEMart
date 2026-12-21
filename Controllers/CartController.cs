using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.Services;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Controllers;

/// <summary>Database-backed shopping cart for the logged-in customer.</summary>
[Authorize]
public class CartController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cartService;

    public CartController(ApplicationDbContext db, ICartService cartService)
    {
        _db = db;
        _cartService = cartService;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var cart = await _cartService.GetCartWithItemsAsync(UserId);
        return View(BuildViewModel(cart));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product is null) return NotFound();

        var cart = await _cartService.GetCartWithItemsAsync(UserId);
        var existing = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var desiredTotal = (existing?.Quantity ?? 0) + quantity;

        var error = StockService.Validate(product.Name, desiredTotal, product.StockQuantity);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectBack(returnUrl, productId);
        }

        if (existing is null)
        {
            _db.CartItems.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity
            });
        }
        else
        {
            existing.Quantity = desiredTotal;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"'{product.Name}' added to your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int cartItemId, int quantity)
    {
        var item = await FindOwnItemAsync(cartItemId);
        if (item is null) return NotFound();

        if (quantity <= 0)
        {
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Item removed from cart.";
            return RedirectToAction(nameof(Index));
        }

        var error = StockService.Validate(item.Product!.Name, quantity, item.Product.StockQuantity);
        if (error is not null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Index));
        }

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Cart updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        var item = await FindOwnItemAsync(cartItemId);
        if (item is null) return NotFound();

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Item removed from cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var cart = await _cartService.GetCartWithItemsAsync(UserId);
        _db.CartItems.RemoveRange(cart.Items);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Your cart has been cleared.";
        return RedirectToAction(nameof(Index));
    }

    private Task<CartItem?> FindOwnItemAsync(int cartItemId)
        => _db.CartItems
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart!.UserId == UserId);

    internal static CartViewModel BuildViewModel(Cart cart)
    {
        var items = cart.Items
            .Where(i => i.Product is not null)
            .OrderBy(i => i.Id)
            .ToList();
        var pricing = PricingService.Calculate(
            items.Select(i => (i.Product!.Price, i.Quantity)));
        return new CartViewModel
        {
            Items = items,
            Subtotal = pricing.Subtotal,
            ShippingFee = pricing.ShippingFee,
            Total = pricing.Total
        };
    }

    private IActionResult RedirectBack(string? returnUrl, int productId)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction("Details", "Products", new { id = productId });
}
