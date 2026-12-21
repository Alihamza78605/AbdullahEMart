using System.ComponentModel.DataAnnotations;

namespace AbdullahEMart.Models;

public class CustomerProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Phone, MaxLength(30)]
    public string? PhoneNumber { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
