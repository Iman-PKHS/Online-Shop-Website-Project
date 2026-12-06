using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Api.Data;
using OnlineShop.Api.Entities.Enums;
using OnlineShop.Api.Helpers;
using OnlineShop.Api.Interfaces;

namespace OnlineShop.Api.Services;

public class AccountMailService : IAccountMailService
{
    private readonly AppDbContext _db;
    private readonly IAccountTokenService _tokens;
    private readonly IEmailSender _sender;
    private readonly EmailSettings _s;
    private readonly ILogger<AccountMailService> _log;

    public AccountMailService(AppDbContext db, IAccountTokenService tokens, IEmailSender sender,
        IOptions<EmailSettings> options, ILogger<AccountMailService> log)
    {
        _db = db; _tokens = tokens; _sender = sender; _s = options.Value; _log = log;
    }

    public Task SendConfirmationAsync(int userId) =>
        SendAsync(userId, EmailTokenPurpose.ConfirmEmail, "confirm-email",
            "تأیید ایمیل", "برای تأیید ایمیل خود روی لینک زیر کلیک کنید:");

    public Task SendPasswordResetAsync(int userId) =>
        SendAsync(userId, EmailTokenPurpose.ResetPassword, "reset-password",
            "بازیابی رمز عبور", "برای انتخاب رمز عبور جدید روی لینک زیر کلیک کنید. اگر شما درخواست نداده‌اید، این ایمیل را نادیده بگیرید:");

    private async Task SendAsync(int userId, EmailTokenPurpose purpose, string path, string subject, string intro)
    {
        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new { u.Email, u.Username })
            .FirstOrDefaultAsync();

        if (user is null) return;

        var raw = await _tokens.CreateAsync(userId, purpose);
        if (raw is null)
        {
            _log.LogWarning("Email limit reached for user {UserId}, {Purpose}", userId, purpose);
            return;
        }

        var link = $"{_s.FrontendBaseUrl.TrimEnd('/')}/{path}?token={Uri.EscapeDataString(raw)}";
        var body = $"<p>سلام {System.Net.WebUtility.HtmlEncode(user.Username)}،</p><p>{intro}</p><p><a href=\"{link}\">{link}</a></p>";

        try
        {
            await _sender.SendAsync(user.Email, subject, body);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Sending {Purpose} email failed for user {UserId}", purpose, userId);
        }
    }
}