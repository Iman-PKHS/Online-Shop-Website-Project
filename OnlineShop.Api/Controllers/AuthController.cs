using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Api.Data;
using OnlineShop.Api.DTOs;
using OnlineShop.Api.Entities;
using OnlineShop.Api.Entities.Enums;
using OnlineShop.Api.Helpers;
using OnlineShop.Api.Interfaces;
using Microsoft.AspNetCore.RateLimiting;

namespace OnlineShop.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    AppDbContext db,
    IPasswordService passwords,
    ITokenService tokens,
    IAccountTokenService accountTokens,
    IAccountMailService mail,
    ILogger<AuthController> log) : ControllerBase
{
    private readonly AppDbContext _db = db;
    private readonly IPasswordService _passwords = passwords;
    private readonly ITokenService _tokens = tokens;
    private readonly ILogger<AuthController> _log = log;
    private readonly IAccountTokenService _accountTokens = accountTokens;
    private readonly IAccountMailService _mail = mail;

    private int? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var Id) ? Id : null;
    }
    
    ////Register
    [EnableRateLimiting("register")] 
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var username = TextNormalizer.NormalizeUsername(request.Username);

        if (username.Length < 3 || username.Length > 50)
            return BadRequest(new { message = "نام کاربری باید بین 3 تا 50 کاراکتر باشد." });

        var email = request.Email.Trim();

        if (await _db.Users.AnyAsync(u => u.Username == username))
            return Conflict(new { message = "این نام کاربری توسط کاربر دیگری انتخاب شده است." });

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "این ایمیل قبلاً ثبت شده است." });
        
        string? postal = null, address = null;
        var hasPostal = !string.IsNullOrWhiteSpace(request.PostalCode);
        var hasAddress = !string.IsNullOrWhiteSpace(request.Address);

        if (hasPostal != hasAddress)
            return BadRequest(new { message = "کد پستی و آدرس باید با هم ارسال شوند." });

        if (hasPostal)
        {
            if (!AddressRules.TryNormalize(request.PostalCode, request.Address, out var p, out var a, out var err))
                return BadRequest(new { message = err });
            postal = p; address = a;
        }

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = _passwords.HashPassword(request.Password),
            Role = UserRole.Customer,
            PostalCode = postal,
            Address = address,
            AddressUpdatedAt = postal is null ? null : DateTime.UtcNow,
        };
        
        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch  (DbUpdateException)
        {
            return Conflict(new { message = "این نام کاریری و یا ایمیل توسط کاربر دیگری درحال استفاده است." });
        }
        await _mail.SendConfirmationAsync(user.Id);
        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "ثبت نام با موفقیت انجام شد. لطفاً وارد شوید.",
            userId = user.Id,
            username = user.Username
        });
    }
    //
    
    ////Login
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var input = TextNormalizer.NormalizeUsername(request.UsernameOrEmail);
        var now = DateTime.UtcNow;

        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Username == input || u.Email == input);

        if (user is not null &&
            user.LockoutUntil is not null &&
            user.LockoutUntil > now)
        {
            var seconds = (int)Math.Ceiling(
                (user.LockoutUntil.Value - now).TotalSeconds);

            Response.Headers.RetryAfter = seconds.ToString();

            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                message = "به دلیل تلاش‌های ناموفق، ورود موقتاً مسدود است. بعداً دوباره تلاش کنید.",
                retryAfterSeconds = seconds
            });
        }

        if (user is null ||
            !_passwords.VerifyPassword(request.Password, user.PasswordHash))
        {
            if (user is not null)
            {
                var uid = user.Id;
                var failed = user.FailedLoginCount + 1;
                var lockUntil = failed >= 5
                    ? now.AddMinutes(15)
                    : (DateTime?)null;

                await _db.Users.Where(u => u.Id == uid).ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.FailedLoginCount, failed >= 5 ? 0 : failed)
                    .SetProperty(u => u.LockoutUntil, lockUntil));

                if (lockUntil is not null)
                {
                    _log.LogWarning(
                        "Account {UserId} locked until {Until}",
                        uid,
                        lockUntil);
                }
            }

            _log.LogWarning("Failed login attempt for {Input}", input);

            return Unauthorized(new
            {
                message = "حساب کاربری با این مشخصات یافت نشد."
            });
        }

        if (!user.IsActive)
        {
            return Unauthorized(new
            {
                message = "این حساب کاربری غیرفعال است."
            });
        }

                if (user.FailedLoginCount != 0 || user.LockoutUntil is not null)
        {
            var uid = user.Id;

            await _db.Users.Where(u => u.Id == uid).ExecuteUpdateAsync(s => s
                .SetProperty(u => u.FailedLoginCount, 0)
                .SetProperty(u => u.LockoutUntil, (DateTime?)null));
        }

        if (!user.EmailConfirmed)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                code = "email_not_confirmed",
                message = "ایمیل شما هنوز تأیید نشده است. لینک تأیید را از ایمیل خود باز کنید."
            });
        }

        return Ok(_tokens.CreateToken(user));
    }
    //

    //// Email confirmation
    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request)
    {
        var userId = await _accountTokens.ConsumeAsync(request.Token, EmailTokenPurpose.ConfirmEmail);
        if (userId is null)
            return BadRequest(new { message = "لینک نامعتبر است یا منقضی شده است." });

        var uid = userId.Value;
        var now = DateTime.UtcNow;
        await _db.Users.Where(u => u.Id == uid)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.EmailConfirmed, true)
                .SetProperty(u => u.EmailConfirmedAt, (DateTime?)now));
            var user = await _db.Users.FirstAsync(u => u.Id == uid);
        
        return Ok(_tokens.CreateToken(user));   // token, expiration, userId, username, role
    }

    [EnableRateLimiting("mail")]
    [HttpPost("resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation(EmailRequest request)
    {
        var email = request.Email.Trim();

        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Email == email && u.IsActive && !u.EmailConfirmed)
            .Select(u => new { u.Id })
            .FirstOrDefaultAsync();

        if (user is not null)
            await _mail.SendConfirmationAsync(user.Id);

        return Ok(new { message = "اگر این ایمیل ثبت شده و تأیید نشده باشد، لینک جدید ارسال می‌شود." });
    }
    //

    ////Forgot password and reset password
    [EnableRateLimiting("mail")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(EmailRequest request)
    {
        var email = request.Email.Trim();

        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Email == email && u.IsActive)
            .Select(u => new { u.Id })
            .FirstOrDefaultAsync();

        if (user is not null)
            await _mail.SendPasswordResetAsync(user.Id);

        return Ok(new { message = "اگر این ایمیل ثبت شده باشد، لینک بازیابی رمز عبور ارسال می‌شود." });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var userId = await _accountTokens.ConsumeAsync(request.Token, EmailTokenPurpose.ResetPassword);
        if (userId is null)
            return BadRequest(new { message = "لینک نامعتبر است یا منقضی شده است." });

        var uid = userId.Value;
        var now = DateTime.UtcNow;
        var hash = _passwords.HashPassword(request.NewPassword);

        await _db.Users.Where(u => u.Id == uid && u.IsActive)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.PasswordHash, hash)
                .SetProperty(u => u.PasswordChangedAt, (DateTime?)now)
                .SetProperty(u => u.EmailConfirmed, true)
                .SetProperty(u => u.EmailConfirmedAt, (DateTime?)now));
        
        return Ok(new { message = "رمز عبور تغییر کرد. اکنون با رمز جدید وارد شوید." });
    }
    //  

    [Authorize]
    [HttpPut("change-username")]
    public async Task<IActionResult> ChangeUsername(ChangeUsernameRequest request)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        var user = await _db.Users.FindAsync(userId.Value);
        if (user is null || !user.IsActive)
            return Unauthorized();

        var newUsername = TextNormalizer.NormalizeUsername(request.NewUsername);

        if (newUsername.Length < 3 || newUsername.Length > 50)
            return BadRequest(new{message = "نام کاربری باید بین 3 تا 50 کاراکتر باشد."});

        if (await _db.Users.AnyAsync(u => u.Username == newUsername && u.Id != user.Id))
            return Conflict(new { message = "این نام کاربری توسط کاربر دیگری انتخاب شده است." });

        user.Username = newUsername;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
             return Conflict(new { message = "این نام کاربری توسط کاربر دیگری انتخاب شده است." });
        }
        
        return Ok(_tokens.CreateToken(user));
    }
    
    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var userId = GetUserId();
        if (userId is null)
            return Unauthorized();

        var user = await _db.Users.FindAsync(userId.Value);
        if (user is null || !user.IsActive)
            return Unauthorized();

        if (!_passwords.VerifyPassword(request.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "رمز عبور فعلی اشتباه است." });

        user.PasswordHash = _passwords.HashPassword(request.NewPassword);
        user.PasswordChangedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();


        return Ok(new { message = "رمز عبور با موفقیت تغییر یافت." });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var uid = userId.Value;
        var now = DateTime.UtcNow;

        await _db.Users.Where(u => u.Id == uid)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.SessionsValidAfter, (DateTime?)now));

        _log.LogInformation("User {UserId} logged out", uid);
        return NoContent();
    }
}