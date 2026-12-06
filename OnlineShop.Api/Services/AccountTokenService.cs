using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Api.Data;
using OnlineShop.Api.Entities;
using OnlineShop.Api.Entities.Enums;
using OnlineShop.Api.Helpers;
using OnlineShop.Api.Interfaces;

namespace OnlineShop.Api.Services;

public class AccountTokenService : IAccountTokenService
{
    private readonly AppDbContext _db;
    private readonly EmailSettings _s;

    public AccountTokenService(AppDbContext db, IOptions<EmailSettings> options)
    {
        _db = db;
        _s = options.Value;
    }

    private static string Hash(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    private static string NewRaw() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    public async Task<string?> CreateAsync(int userId, EmailTokenPurpose purpose)
    {
        var now = DateTime.UtcNow;
        var since = now.AddHours(-1);

        var recent = await _db.EmailTokens
            .CountAsync(t => t.UserId == userId && t.Purpose == purpose && t.CreatedAt >= since);

        if (recent >= _s.MaxPerHour) return null;

        // older unused links of this kind stop working
        await _db.EmailTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now));

        var hours = purpose == EmailTokenPurpose.ConfirmEmail ? _s.ConfirmHours : _s.ResetHours;
        var raw = NewRaw();

        _db.EmailTokens.Add(new EmailToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = Hash(raw),
            CreatedAt = now,
            ExpiresAt = now.AddHours(hours)
        });
        await _db.SaveChangesAsync();

        return raw;
    }

    public async Task<int?> ConsumeAsync(string rawToken, EmailTokenPurpose purpose)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;

        var hash = Hash(rawToken.Trim());
        var now = DateTime.UtcNow;

        var found = await _db.EmailTokens.AsNoTracking()
            .Where(t => t.TokenHash == hash && t.Purpose == purpose)
            .Select(t => new { t.Id, t.UserId })
            .FirstOrDefaultAsync();

        if (found is null) return null;

        var id = found.Id;
        var used = await _db.EmailTokens
            .Where(t => t.Id == id && t.UsedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now));

        return used == 1 ? found.UserId : null;   // 0 = expired or already used
    }
}