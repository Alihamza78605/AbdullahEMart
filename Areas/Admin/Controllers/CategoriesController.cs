using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.Services;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Areas.Admin.Controllers;

/// <summary>Admin category management (CRUD).</summary>
public class CategoriesController : AdminBaseController
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var categories = await _db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(categories);
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == model.Name.Trim()))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");

        if (!ModelState.IsValid) return View(model);

        var category = new Category
        {
            Name = model.Name.Trim(),
            Slug = await UniqueSlugAsync(model.Name, null),
            Description = model.Description?.Trim(),
            IsActive = model.IsActive
        };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{category.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CategoryFormViewModel model)
    {
        var category = await _db.Categories.FindAsync(model.Id);
        if (category is null) return NotFound();

        if (await _db.Categories.AnyAsync(c => c.Name == model.Name.Trim() && c.Id != model.Id))
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");

        if (!ModelState.IsValid) return View(model);

        category.Name = model.Name.Trim();
        category.Slug = await UniqueSlugAsync(model.Name, category.Id);
        category.Description = model.Description?.Trim();
        category.IsActive = model.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{category.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound();

        if (category.Products.Count > 0)
        {
            category.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Success"] =
                $"'{category.Name}' still has products, so it was deactivated instead of deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category '{category.Name}' deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> UniqueSlugAsync(string name, int? excludeId)
    {
        var baseSlug = SlugHelper.Generate(name);
        var slug = baseSlug;
        var counter = 2;
        while (await _db.Categories.AnyAsync(c => c.Slug == slug && c.Id != excludeId))
            slug = $"{baseSlug}-{counter++}";
        return slug;
    }
}
