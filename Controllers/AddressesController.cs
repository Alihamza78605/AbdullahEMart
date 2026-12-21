using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Controllers;

/// <summary>Delivery address book for the logged-in customer.</summary>
[Authorize]
public class AddressesController : Controller
{
    private readonly ApplicationDbContext _db;

    public AddressesController(ApplicationDbContext db) => _db = db;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var addresses = await _db.Addresses
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Label)
            .ToListAsync();
        return View(addresses);
    }

    [HttpGet]
    public IActionResult Create(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new AddressViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AddressViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        var address = new Address
        {
            UserId = UserId,
            Label = model.Label,
            RecipientName = model.RecipientName,
            PhoneNumber = model.PhoneNumber,
            StreetAddress = model.StreetAddress,
            City = model.City,
            Province = model.Province,
            PostalCode = model.PostalCode,
            IsDefault = model.IsDefault ||
                        !await _db.Addresses.AnyAsync(a => a.UserId == UserId)
        };

        if (address.IsDefault) await ClearDefaultAsync();
        _db.Addresses.Add(address);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Address added.";
        return RedirectAfterSave(returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var address = await FindOwnAsync(id);
        if (address is null) return NotFound();
        return View(new AddressViewModel
        {
            Id = address.Id,
            Label = address.Label,
            RecipientName = address.RecipientName,
            PhoneNumber = address.PhoneNumber,
            StreetAddress = address.StreetAddress,
            City = address.City,
            Province = address.Province,
            PostalCode = address.PostalCode,
            IsDefault = address.IsDefault
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AddressViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var address = await FindOwnAsync(model.Id);
        if (address is null) return NotFound();

        address.Label = model.Label;
        address.RecipientName = model.RecipientName;
        address.PhoneNumber = model.PhoneNumber;
        address.StreetAddress = model.StreetAddress;
        address.City = model.City;
        address.Province = model.Province;
        address.PostalCode = model.PostalCode;

        if (model.IsDefault && !address.IsDefault)
        {
            await ClearDefaultAsync();
            address.IsDefault = true;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Address updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var address = await FindOwnAsync(id);
        if (address is null) return NotFound();

        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Address deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefault(int id)
    {
        var address = await FindOwnAsync(id);
        if (address is null) return NotFound();

        await ClearDefaultAsync();
        address.IsDefault = true;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Default address updated.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Address?> FindOwnAsync(int id)
        => _db.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == UserId);

    private async Task ClearDefaultAsync()
    {
        var defaults = await _db.Addresses
            .Where(a => a.UserId == UserId && a.IsDefault).ToListAsync();
        foreach (var d in defaults) d.IsDefault = false;
    }

    private IActionResult RedirectAfterSave(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index));
}
