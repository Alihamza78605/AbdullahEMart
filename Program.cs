using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Data;
using AbdullahEMart.Models;
using AbdullahEMart.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Database: SQL Server is the assignment database (EF Core Code-First +
// migrations). Setting DatabaseProvider=Sqlite switches to a local SQLite
// file purely as a convenience demo/test fallback when SQL Server is not
// available. The connection string always comes from configuration /
// environment variables, never from hard-coded secrets in code.
// ---------------------------------------------------------------------------
var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString, sql =>
            sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null));
    }
});

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// Persist Data Protection keys (used for auth cookies / antiforgery) to a
// folder inside the app so logins survive restarts on shared hosting
// (e.g. MonsterASP.NET) and in Docker. Falls back to defaults if the
// folder cannot be created.
try
{
    var keyPath = builder.Configuration["DataProtection:KeyPath"]
        ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
    Directory.CreateDirectory(keyPath);
    builder.Services.AddDataProtection()
        .SetApplicationName("AbdullahEMart")
        .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
}
catch
{
    builder.Services.AddDataProtection().SetApplicationName("AbdullahEMart");
}

builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IImageUploadService, ImageUploadService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Apply migrations (SQL Server) / create schema (SQLite fallback) and seed
// roles, demo accounts, categories and products. Retries because in Docker
// Compose the SQL Server container may still be starting.
await DbInitializer.InitializeAsync(app.Services, app.Configuration, databaseProvider, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// HTTPS redirection is OPT-IN via configuration (EnableHttpsRedirection=true)
// because the Docker demo serves plain HTTP on port 8080 and free shared
// hosting may be HTTP-only. Enable it only when the host provides HTTPS.
var enableHttps = builder.Configuration.GetValue<bool>("EnableHttpsRedirection")
    || !string.IsNullOrEmpty(builder.Configuration["ASPNETCORE_HTTPS_PORT"]);
if (enableHttps)
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Exposed so integration tests could use WebApplicationFactory if desired.
public partial class Program { }
