using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AbdullahEMart.Models;
using AbdullahEMart.Services;

namespace AbdullahEMart.Data;

/// <summary>
/// Applies the database schema and seeds demo data on startup.
/// SQL Server: EF Core migrations are applied (Migrate).
/// SQLite fallback: EnsureCreated is used because the committed migrations
/// target SQL Server.
/// Seed account passwords can be overridden through configuration, e.g.
/// environment variables Seed__AdminPassword / Seed__CustomerPassword.
/// </summary>
public static class DbInitializer
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    public static async Task InitializeAsync(
        IServiceProvider services, IConfiguration config, string provider, ILogger logger)
    {
        const int maxAttempts = 12;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var scope = services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
                    await db.Database.EnsureCreatedAsync();
                else
                    await db.Database.MigrateAsync();

                await SeedAsync(scope.ServiceProvider, db, config);
                logger.LogInformation("Database ready ({Provider}).", provider);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                // SQL Server in Docker may need a few seconds before it
                // accepts connections, even after the healthcheck passes.
                logger.LogWarning(ex,
                    "Database not ready yet (attempt {Attempt}/{Max}). Retrying in 5s...",
                    attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }
    }

    private static async Task SeedAsync(IServiceProvider sp, ApplicationDbContext db, IConfiguration config)
    {
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var adminEmail = config["Seed:AdminEmail"] ?? "admin@abdullahemart.pk";
        var adminPassword = config["Seed:AdminPassword"] ?? "Admin@123";
        var customerEmail = config["Seed:CustomerEmail"] ?? "customer@abdullahemart.pk";
        var customerPassword = config["Seed:CustomerPassword"] ?? "Customer@123";

        var admin = await EnsureUserAsync(userManager, db, adminEmail, adminPassword,
            "Abdullah E Mart Admin", AdminRole, "Lahore", "0300-1234567");
        var customer = await EnsureUserAsync(userManager, db, customerEmail, customerPassword,
            "Ahmed Raza", CustomerRole, "Lahore", "0321-5551234");
        var fatima = await EnsureUserAsync(userManager, db, "fatima.khan@example.com", customerPassword,
            "Fatima Khan", CustomerRole, "Karachi", "0333-5559876");
        var ali = await EnsureUserAsync(userManager, db, "ali.raza@example.com", customerPassword,
            "Ali Raza", CustomerRole, "Islamabad", "0345-5554321");

        await EnsureAddressAsync(db, customer, "Home", "Ahmed Raza", "0321-5551234",
            "House 12, Street 4, DHA Phase 5", "Lahore", "Punjab", "54000", isDefault: true);
        await EnsureAddressAsync(db, customer, "Office", "Ahmed Raza", "0321-5551234",
            "Office 301, Arfa Software Technology Park, Ferozepur Road", "Lahore", "Punjab", "54600", isDefault: false);
        await EnsureAddressAsync(db, fatima, "Home", "Fatima Khan", "0333-5559876",
            "Flat 8B, Clifton Block 5", "Karachi", "Sindh", "75600", isDefault: true);
        await EnsureAddressAsync(db, ali, "Home", "Ali Raza", "0345-5554321",
            "House 45, Sector F-11/2", "Islamabad", "Islamabad Capital Territory", "44000", isDefault: true);

        if (await db.Categories.AnyAsync())
            return; // Catalog already seeded.

        var categories = new[]
        {
            new Category { Name = "Smartphones", Slug = "smartphones", Description = "Latest Android and iPhone models with official warranty." },
            new Category { Name = "Audio", Slug = "audio", Description = "Headphones, earbuds and speakers from Sony, JBL and Apple." },
            new Category { Name = "Wearables", Slug = "wearables", Description = "Smartwatches and fitness bands to track your health." },
            new Category { Name = "Computing", Slug = "computing", Description = "Laptops, keyboards, mice and networking gear." },
            new Category { Name = "Gaming", Slug = "gaming", Description = "Controllers and accessories for PlayStation and Xbox." },
            new Category { Name = "Accessories", Slug = "accessories", Description = "Chargers, power banks, cables and smart-home devices." }
        };
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        Category Cat(string slug) => categories.Single(c => c.Slug == slug);

        var products = new List<Product>
        {
            P("Samsung Galaxy A55 5G (8GB/256GB)", "smartphones", 139999, 154999, 14, true,
              "6.6-inch Super AMOLED 120Hz display, Exynos 1480, 50MP OIS camera, IP67 water resistance and a 5000mAh battery. Official Samsung Pakistan warranty."),
            P("Xiaomi Redmi Note 13 Pro (8GB/256GB)", "smartphones", 84999, 92999, 22, true,
              "200MP pro-grade camera, 6.67-inch AMOLED 120Hz display, 67W turbo charging and Gorilla Glass Victus protection."),
            P("Apple iPhone 15 (128GB)", "smartphones", 294999, null, 6, true,
              "Dynamic Island, 48MP main camera, A16 Bionic chip and USB-C. PTA approved with FaceTime."),
            P("Infinix Note 40 (8GB/256GB)", "smartphones", 54999, 62999, 0, false,
              "AMOLED 120Hz display, 108MP camera, 45W fast charge plus 20W MagCharge wireless charging."),
            P("Sony WH-1000XM5 Wireless Headphones", "audio", 94999, 109999, 9, true,
              "Industry-leading noise cancellation, 30-hour battery, crystal-clear hands-free calling and ultra-comfortable lightweight design."),
            P("JBL Flip 6 Portable Bluetooth Speaker", "audio", 32999, 37999, 18, false,
              "Bold JBL Original Pro sound, IP67 waterproof and dustproof, 12 hours of playtime — perfect for trips and gatherings."),
            P("Apple AirPods Pro (2nd Generation)", "audio", 74999, 82999, 3, true,
              "Up to 2x more Active Noise Cancelling, Adaptive Transparency, personalised spatial audio and MagSafe USB-C charging case."),
            P("Amazfit GTS 4 Smartwatch", "wearables", 42999, 47999, 12, false,
              "1.75-inch AMOLED display, dual-band GPS, 150+ sports modes, Bluetooth calls and up to 8 days of battery life."),
            P("Xiaomi Mi Smart Band 8", "wearables", 8999, 10999, 40, false,
              "1.62-inch AMOLED display, 150+ fitness modes, SpO2 and heart-rate tracking, 16-day battery life."),
            P("HP Pavilion 15 Laptop (Core i5, 16GB, 512GB SSD)", "computing", 214999, 239999, 5, true,
              "13th Gen Intel Core i5, 16GB RAM, 512GB NVMe SSD, 15.6-inch Full HD anti-glare display and backlit keyboard. Ideal for students and professionals."),
            P("Logitech MX Master 3S Wireless Mouse", "computing", 28999, 32999, 16, false,
              "8K DPI tracking on any surface, quiet clicks, MagSpeed scrolling and up to 70 days of battery on a full charge."),
            P("Redragon K552 Mechanical Gaming Keyboard", "computing", 11999, 14999, 2, false,
              "Compact tenkeyless design, hot-swappable mechanical switches, RGB backlighting and a solid metal frame."),
            P("Sony DualSense Wireless Controller (PS5)", "gaming", 21999, 24999, 20, true,
              "Haptic feedback, adaptive triggers and a built-in microphone for a deeper, more immersive PS5 gaming experience."),
            P("Xbox Wireless Controller (Carbon Black)", "gaming", 18999, null, 11, false,
              "Textured grip, hybrid D-pad, Bluetooth and USB-C connectivity for Xbox Series X|S, PC and mobile."),
            P("Anker PowerCore 20000mAh Power Bank", "accessories", 9999, 12999, 35, false,
              "High-capacity 20000mAh power bank with PowerIQ fast charging — charges a typical smartphone up to 5 times."),
            P("Ugreen Nexode 65W GaN Fast Charger", "accessories", 6499, 7999, 50, false,
              "65W GaN II fast charger with 2 USB-C and 1 USB-A ports. Charge a laptop and two phones at the same time."),
            P("TP-Link Archer AX23 Wi-Fi 6 Router", "computing", 14999, 17999, 13, false,
              "AX1800 dual-band Wi-Fi 6, OFDMA and MU-MIMO for smooth 4K streaming and lag-free gaming across the home."),
            P("Amazon Echo Dot (5th Generation)", "accessories", 16999, 19999, 8, false,
              "Smart speaker with Alexa, bigger vibrant sound, motion and temperature sensors for smart-home routines.")
        };

        Product P(string name, string categorySlug, decimal price, decimal? compareAt,
                  int stock, bool featured, string description)
        {
            var slug = SlugHelper.Generate(name);
            return new Product
            {
                Name = name,
                Slug = slug,
                Description = description,
                Price = price,
                CompareAtPrice = compareAt,
                StockQuantity = stock,
                IsFeatured = featured,
                IsActive = true,
                Category = Cat(categorySlug),
                ImageUrl = $"/images/products/{slug}.svg"
            };
        }

        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        Product Prod(string part) => products.Single(p => p.Name.Contains(part));

        // ---- Sample orders so history, reports and reviews have real data ----
        var delivered1 = MakeOrder(customer, "AEM-SEED-100001", OrderStatus.Delivered,
            DateTime.UtcNow.AddDays(-12),
            (Prod("Sony WH-1000XM5"), 1), (Prod("Anker PowerCore"), 1), (Prod("Mi Smart Band 8"), 1));
        var delivered2 = MakeOrder(fatima, "AEM-SEED-100002", OrderStatus.Delivered,
            DateTime.UtcNow.AddDays(-6),
            (Prod("JBL Flip 6"), 1), (Prod("Ugreen Nexode"), 2));
        var pending = MakeOrder(ali, "AEM-SEED-100003", OrderStatus.Pending,
            DateTime.UtcNow.AddDays(-1),
            (Prod("DualSense"), 1), (Prod("Mi Smart Band 8"), 2));

        db.Orders.AddRange(delivered1, delivered2, pending);
        await db.SaveChangesAsync();

        db.Reviews.AddRange(
            new Review { Product = Prod("Sony WH-1000XM5"), User = customer, Rating = 5,
                Title = "Best noise cancelling I have used",
                Comment = "The ANC is superb on flights and in the office. Battery easily lasts the whole week. Highly recommended.",
                CreatedAt = DateTime.UtcNow.AddDays(-9) },
            new Review { Product = Prod("Anker PowerCore"), User = customer, Rating = 5,
                Title = "Charges my phone 4-5 times",
                Comment = "Solid build quality and genuinely fast charging. A must-have for travel and load-shedding.",
                CreatedAt = DateTime.UtcNow.AddDays(-9) },
            new Review { Product = Prod("Mi Smart Band 8"), User = customer, Rating = 4,
                Title = "Great value for money",
                Comment = "Bright AMOLED screen and accurate step tracking. The strap could be softer, otherwise excellent.",
                CreatedAt = DateTime.UtcNow.AddDays(-8) },
            new Review { Product = Prod("JBL Flip 6"), User = fatima, Rating = 5,
                Title = "Amazing sound for its size",
                Comment = "Used it at a beach picnic in Karachi — loud, clear and completely waterproof. Delivery was quick too.",
                CreatedAt = DateTime.UtcNow.AddDays(-4) },
            new Review { Product = Prod("Ugreen Nexode"), User = fatima, Rating = 5,
                Title = "One charger for everything",
                Comment = "Charges my laptop and phone together without getting hot. Bought a second one for the office.",
                CreatedAt = DateTime.UtcNow.AddDays(-4) });
        await db.SaveChangesAsync();

        Order MakeOrder(ApplicationUser user, string number, OrderStatus status,
                        DateTime placedAt, params (Product Product, int Qty)[] lines)
        {
            var items = lines.Select(l => new OrderItem
            {
                Product = l.Product,
                ProductName = l.Product.Name,
                UnitPrice = l.Product.Price,
                Quantity = l.Qty
            }).ToList();

            var pricing = PricingService.Calculate(items.Select(i => (i.UnitPrice, i.Quantity)));
            var address = db.Addresses.Local.FirstOrDefault(a => a.UserId == user.Id);

            return new Order
            {
                OrderNumber = number,
                User = user,
                Address = address,
                DeliveryName = address?.RecipientName ?? user.FullName,
                DeliveryPhone = address?.PhoneNumber ?? "0300-0000000",
                DeliveryStreet = address?.StreetAddress ?? "Seed address",
                DeliveryCity = address?.City ?? "Lahore",
                DeliveryProvince = address?.Province ?? "Punjab",
                DeliveryPostalCode = address?.PostalCode,
                Status = status,
                Subtotal = pricing.Subtotal,
                ShippingFee = pricing.ShippingFee,
                TotalAmount = pricing.Total,
                PlacedAt = placedAt,
                UpdatedAt = placedAt,
                Items = items,
                Payment = new Payment
                {
                    Method = PaymentMethod.CashOnDelivery,
                    Status = status == OrderStatus.Delivered ? PaymentStatus.Paid : PaymentStatus.Pending,
                    Amount = pricing.Total,
                    PaidAt = status == OrderStatus.Delivered ? placedAt.AddDays(2) : null
                }
            };
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, ApplicationDbContext db,
        string email, string password, string fullName, string role, string city, string phone)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                PhoneNumber = phone
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        if (!await db.CustomerProfiles.AnyAsync(p => p.UserId == user.Id))
        {
            db.CustomerProfiles.Add(new CustomerProfile
            {
                UserId = user.Id,
                FullName = fullName,
                PhoneNumber = phone,
                City = city
            });
            await db.SaveChangesAsync();
        }

        return user;
    }

    private static async Task EnsureAddressAsync(
        ApplicationDbContext db, ApplicationUser user, string label, string recipient,
        string phone, string street, string city, string province, string postal, bool isDefault)
    {
        if (await db.Addresses.AnyAsync(a => a.UserId == user.Id && a.Label == label))
            return;

        db.Addresses.Add(new Address
        {
            UserId = user.Id,
            Label = label,
            RecipientName = recipient,
            PhoneNumber = phone,
            StreetAddress = street,
            City = city,
            Province = province,
            PostalCode = postal,
            IsDefault = isDefault
        });
        await db.SaveChangesAsync();
    }
}
