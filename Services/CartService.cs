using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;

namespace AbdullahEMart.Services;

public interface ICartService
{
    Task<Cart> GetOrCreateCartAsync(string userId);
    Task<Cart> GetCartWithItemsAsync(string userId);
    Task<int> GetItemCountAsync(string userId);
}

/// <summary>Database-backed cart, one per logged-in customer.</summary>
public class CartService : ICartService
{
    private readonly ApplicationDbContext _db;

    public CartService(ApplicationDbContext db) => _db = db;

    public async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<Cart> GetCartWithItemsAsync(string userId)
    {
        var cart = await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p!.Category)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    public async Task<int> GetItemCountAsync(string userId)
        => await _db.CartItems
            .Where(i => i.Cart!.UserId == userId)
            .SumAsync(i => (int?)i.Quantity) ?? 0;
}
