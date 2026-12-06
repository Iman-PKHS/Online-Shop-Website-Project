using Microsoft.EntityFrameworkCore;
using OnlineShop.Api.Entities;
using OnlineShop.Api.Entities.Enums;
using OnlineShop.Api.Helpers;
using Microsoft.Extensions.Configuration;

namespace OnlineShop.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config)
    {
        // 1. Admin user
        var adminPassword = config["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(adminPassword) || adminPassword.Length < 8)
            adminPassword = "Admin@12345";

        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            db.Users.Add(new User
            {
                Username = "admin",
                Email = "admin@shop.local",
                EmailConfirmed = true,
                EmailConfirmedAt = DateTime.UtcNow,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Role = UserRole.Admin
            });
            await db.SaveChangesAsync();
        }

        // 2. Categories and items
        if (!await db.Categories.AnyAsync() && !await db.Items.AnyAsync())
        {
            var thread = new Category { Name = TextNormalizer.Normalize("نخ") };
            var interfacing    = new Category { Name = TextNormalizer.Normalize("پارچه رابط") };
            var button   = new Category { Name = TextNormalizer.Normalize("دکمه") };
            var tools  = new Category { Name = TextNormalizer.Normalize("لوازم خیاطی") };

            db.Items.AddRange(
                new Item
                {
                    Name = TextNormalizer.Normalize("قیچی استاندار خیاطی"),
                    Description = TextNormalizer.Normalize("قیچی استاندار خیاطی"),
                    Price = 2_500_000,
                    StockQuantity = 50,
                    ImageUrl = "https://example.com/img/1.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = tools } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("سانتیمتر 1.5 متری"),
                    Description = TextNormalizer.Normalize("سانتیمتر 1.5 متری"),
                    Price = 1_250_000,
                    StockQuantity = 100,
                    ImageUrl = "https://example.com/img/2.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = tools } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("بسته 100 تایی سوزن ته‌گرد"),
                    Description = TextNormalizer.Normalize("بسته 100 تایی سوزن ته‌گرد"),
                    Price = 3_000_000,
                    StockQuantity = 100,
                    ImageUrl = "https://example.com/img/3.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = tools } }
                },                
                new Item
                {
                    Name = TextNormalizer.Normalize("دکمه پلاستیکی تکی"),
                    Description = TextNormalizer.Normalize("دکمه پلاستیکی تکی"),
                    Price = 500_000,
                    StockQuantity = 1000,
                    ImageUrl = "https://example.com/img/4.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = button } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("بسته 24 تایی دکمه فلزی"),
                    Description = TextNormalizer.Normalize("بسته 24 تای دکمه فلزی"),
                    Price = 15_000_000,
                    StockQuantity = 50,
                    ImageUrl = "https://example.com/img/5.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = button } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("بسته 25 تایی قرقره نخ ابریشم"),
                    Description = TextNormalizer.Normalize("بسته 25 تایی قرقره نخ ابریشم"),
                    Price = 50_000_000,
                    StockQuantity = 50,
                    ImageUrl = "https://example.com/img/6.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = thread } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("دوک 500 متری نخ پنبه"),
                    Description = TextNormalizer.Normalize("دوک 500 متری نخ پنبه"),
                    Price = 65_000_000,
                    StockQuantity = 75,
                    ImageUrl = "https://example.com/img/7.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = thread } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("پارچه رابط 1 متری پرشین"),
                    Description = TextNormalizer.Normalize("پارچه رابط 1 متری پرشین"),
                    Price = 4_000_000,
                    StockQuantity = 150,
                    ImageUrl = "https://example.com/img/8.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = interfacing } }
                }
            );

            await db.SaveChangesAsync();
        }
    }
}