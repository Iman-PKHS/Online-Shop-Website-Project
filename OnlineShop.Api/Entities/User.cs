using OnlineShop.Api.Entities.Enums;

namespace OnlineShop.Api.Entities;

public class User
{
    // Properties
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public DateTime? EmailConfirmedAt { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime? PasswordChangedAt { get; set; }
    public string? PostalCode { get; set; }
    public string? Address { get; set; }
    public DateTime? AddressUpdatedAt { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutUntil { get; set; }
    public DateTime? SessionsValidAfter { get; set; }
    //

    //Navigations
    public Cart? Cart { get; set; }
    public Wishlist? Wishlist { get; set; }
    public List<Order> Orders { get; set; } = new();
    public List<Rating> Ratings { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
    //
}