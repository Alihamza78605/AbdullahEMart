using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.ViewModels;

namespace AbdullahEMart.Controllers;

/// <summary>Customer profile: view, update, change password.</summary>
[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public ProfileController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var user = await GetUserWithProfileAsync();
        if (user is null) return Challenge();
        ViewBag.AddressCount = await _db.Addresses.CountAsync(a => a.UserId == user.Id);
        ViewBag.OrderCount = await _db.Orders.CountAsync(o => o.UserId == user.Id);
        return View(user);
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await GetUserWithProfileAsync();
        if (user is null) return Challenge();

        return View(new ProfileEditViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.CustomerProfile?.PhoneNumber ?? user.PhoneNumber,
            City = user.CustomerProfile?.City,
            DateOfBirth = user.CustomerProfile?.DateOfBirth
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await GetUserWithProfileAsync();
        if (user is null) return Challenge();

        // Email is the login name; if it changes it must stay unique.
        if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _userManager.FindByEmailAsync(model.Email);
            if (existing is not null && existing.Id != user.Id)
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
                return View(model);
            }
            await _userManager.SetEmailAsync(user, model.Email);
            await _userManager.SetUserNameAsync(user, model.Email);
        }

        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        await _userManager.UpdateAsync(user);

        var profile = user.CustomerProfile ?? new CustomerProfile { UserId = user.Id };
        profile.FullName = model.FullName;
        profile.PhoneNumber = model.PhoneNumber;
        profile.City = model.City;
        profile.DateOfBirth = model.DateOfBirth;
        profile.UpdatedAt = DateTime.UtcNow;
        if (user.CustomerProfile is null) _db.CustomerProfiles.Add(profile);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _userManager.ChangePasswordAsync(
            user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ApplicationUser?> GetUserWithProfileAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return null;
        user.CustomerProfile = await _db.CustomerProfiles
            .FirstOrDefaultAsync(p => p.UserId == user.Id);
        return user;
    }
}
