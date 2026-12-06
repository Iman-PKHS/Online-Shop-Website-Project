using System.ComponentModel.DataAnnotations;

namespace OnlineShop.Api.DTOs;

public class ConfirmEmailRequest
{
    [Required(ErrorMessage = "توکن الزامی است.")]
    public string Token { get; set; } = string.Empty;
}

public class EmailRequest
{
    [Required, EmailAddress, MaxLength(254)]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    [Required(ErrorMessage = "توکن الزامی است.")]
    public string Token { get; set; } = string.Empty;

    [Required, StringLength(64, MinimumLength = 8, ErrorMessage = "رمز عبور باید بین ۸ تا ۶۴ کاراکتر باشد.")]
    public string NewPassword { get; set; } = string.Empty;
}