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
            var fabric  = new Category { Name = TextNormalizer.Normalize("پارچه") };

            db.Items.AddRange(
                new Item
                {
                    Name = TextNormalizer.Normalize("قیچی استاندارد خیاطی"),
                    Description = TextNormalizer.Normalize("قیچی استاندارد خیاطی"),
                    Price = 2_500_000,
                    StockQuantity = 50,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/vintage-tailoring-scissors.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = tools } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("سانتیمتر 1.5 متری استاندارد"),
                    Description = TextNormalizer.Normalize("سانتیمتر 1.5 متری استاندارد"),
                    Price = 1_250_000,
                    StockQuantity = 100,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/standard-measuring-tape-1-5m-pack.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = tools } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("بسته 100 تایی سوزن ته‌گرد"),
                    Description = TextNormalizer.Normalize("بسته 100 تایی سوزن ته‌گرد صفید"),
                    Price = 3_000_000,
                    StockQuantity = 100,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/vintage-straight-pins-100-pack.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = tools } }
                },                
                new Item
                {
                    Name = TextNormalizer.Normalize("دکمه پلاستیکی تکی طرح صدف"),
                    Description = TextNormalizer.Normalize("دکمه پلاستیکی تکی طرح صدف به رنگ صورتی"),
                    Price = 500_000,
                    StockQuantity = 1000,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/pink-shell-design-single-button.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = button } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("بسته 24 تایی دکمه فلزی برنزی"),
                    Description = TextNormalizer.Normalize("بسته 24 تای دکمه فلزی برنزی"),
                    Price = 15_000_000,
                    StockQuantity = 50,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/vintage-metal-buttons-24-pack.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = button } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("بسته 25 تایی قرقره نخ پلی‌استر"),
                    Description = TextNormalizer.Normalize("بسته 25 تایی قرقره نخ پلی‌استر به رنگ صورتی"),
                    Price = 50_000_000,
                    StockQuantity = 50,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/original-pink-polyester-thread-25-pack.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = thread } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("دوک 500 متری نخ ابریشم"),
                    Description = TextNormalizer.Normalize("دوک 500 متری نخ ابریشم به رنگ سفید"),
                    Price = 65_000_000,
                    StockQuantity = 75,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/white-silk-thread-500m-spindle.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = thread } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("پارچه رابط 1 متری پرشین"),
                    Description = TextNormalizer.Normalize("پارچه رابط 1 متری پرشین به رنگ شتری"),
                    Price = 4_000_000,
                    StockQuantity = 150,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/vintage-textile-craft-flat-lay.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = interfacing } }
                },
                new Item
                {
                    Name = TextNormalizer.Normalize("پارچه 5 متری توری طرح گل"),
                    Description = TextNormalizer.Normalize("پارچه 5 متری توری طرح گل به رنگ بنفش"),
                    Price = 40_000_000,
                    StockQuantity = 25,
                    ImageUrl = "https://raw.githubusercontent.com/Iman-PKHS/Online-Shop-images/main/dark-violet-floral-lace-fabric-100m.jpg",
                    ItemCategories = new List<ItemCategory> { new() { Category = fabric } }
                }
            );

            await db.SaveChangesAsync();
        }
    }
}