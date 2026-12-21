namespace AbdullahEMart.Services;

public interface IImageUploadService
{
    /// <returns>Web-relative URL of the saved image, e.g. /uploads/products/abc.jpg</returns>
    Task<string> SaveProductImageAsync(IFormFile file);
    void DeleteIfUploaded(string? imageUrl);
    string? Validate(IFormFile file);
}

/// <summary>
/// Validates and stores admin-uploaded product images under
/// wwwroot/uploads/products with a unique file name.
/// </summary>
public class ImageUploadService : IImageUploadService
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".svg" };
    private const long MaxBytes = 3 * 1024 * 1024; // 3 MB

    private readonly IWebHostEnvironment _env;

    public ImageUploadService(IWebHostEnvironment env) => _env = env;

    public string? Validate(IFormFile file)
    {
        if (file.Length == 0) return "The uploaded image is empty.";
        if (file.Length > MaxBytes) return "Product image must be 3 MB or smaller.";
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return "Only JPG, PNG, WEBP or SVG images are allowed.";
        return null;
    }

    public async Task<string> SaveProductImageAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var folder = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, fileName);
        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);
        return $"/uploads/products/{fileName}";
    }

    public void DeleteIfUploaded(string? imageUrl)
    {
        // Only delete files we uploaded; seeded images under /images stay.
        if (string.IsNullOrEmpty(imageUrl) ||
            !imageUrl.StartsWith("/uploads/products/", StringComparison.OrdinalIgnoreCase))
            return;

        var path = Path.Combine(_env.WebRootPath, imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path)) File.Delete(path);
    }
}
