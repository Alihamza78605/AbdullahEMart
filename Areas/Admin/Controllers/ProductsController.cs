using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.Services;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>Admin product management (CRUD + image upload + stock).</summary>
public class ProductsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IImageUploadService _images;

    public ProductsController(ApplicationDbContext db, IImageUploadService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Products.Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search.Trim()));

        ViewBag.Search = search;
        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
        => View(await BuildFormAsync(new ProductFormViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (model.Image is not null)
        {
            var imageError = _images.Validate(model.Image);
            if (imageError is not null) ModelState.AddModelError(nameof(model.Image), imageError);
        }

        if (!ModelState.IsValid) return View(await BuildFormAsync(model));

        var product = new Product
        {
            Name = model.Name.Trim(),
            Slug = await UniqueSlugAsync(model.Name, excludeId: null),
            Description = model.Description.Trim(),
            Price = model.Price,
            CompareAtPrice = model.CompareAtPrice,
            StockQuantity = model.StockQuantity,
            CategoryId = model.CategoryId,
            IsActive = model.IsActive,
            IsFeatured = model.IsFeatured,
            ImageUrl = model.Image is null
                ? "/images/products/placeholder.svg"
                : await _images.SaveProductImageAsync(model.Image)
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        return View(await BuildFormAsync(new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            CompareAtPrice = product.CompareAtPrice,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            IsActive = product.IsActive,
            IsFeatured = product.IsFeatured,
            CurrentImageUrl = product.ImageUrl
        }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductFormViewModel model)
    {
        var product = await _db.Products.FindAsync(model.Id);
        if (product is null) return NotFound();

        if (model.Image is not null)
        {
            var imageError = _images.Validate(model.Image);
            if (imageError is not null) ModelState.AddModelError(nameof(model.Image), imageError);
        }

        if (!ModelState.IsValid)
        {
            model.CurrentImageUrl = product.ImageUrl;
            return View(await BuildFormAsync(model));
        }

        product.Name = model.Name.Trim();
        product.Slug = await UniqueSlugAsync(model.Name, product.Id);
        product.Description = model.Description.Trim();
        product.Price = model.Price;
        product.CompareAtPrice = model.CompareAtPrice;
        product.StockQuantity = model.StockQuantity;
        product.CategoryId = model.CategoryId;
        product.IsActive = model.IsActive;
        product.IsFeatured = model.IsFeatured;

        if (model.Image is not null)
        {
            var oldImage = product.ImageUrl;
            product.ImageUrl = await _images.SaveProductImageAsync(model.Image);
            _images.DeleteIfUploaded(oldImage);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return NotFound();

        var hasOrders = await _db.OrderItems.AnyAsync(i => i.ProductId == id);
        if (hasOrders)
        {
            // Order history must stay intact: deactivate instead of deleting.
            product.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Success"] =
                $"'{product.Name}' has order history, so it was deactivated instead of deleted.";
            return RedirectToAction(nameof(Index));
        }

        _images.DeleteIfUploaded(product.ImageUrl);
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProductFormViewModel> BuildFormAsync(ProductFormViewModel model)
    {
        model.CategoryOptions = await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToListAsync();
        return model;
    }

    private async Task<string> UniqueSlugAsync(string name, int? excludeId)
    {
        var baseSlug = SlugHelper.Generate(name);
        var slug = baseSlug;
        var counter = 2;
        while (await _db.Products.AnyAsync(p => p.Slug == slug && p.Id != excludeId))
            slug = $"{baseSlug}-{counter++}";
        return slug;
    }
}
