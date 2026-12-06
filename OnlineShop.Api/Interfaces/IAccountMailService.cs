using OnlineShop.Api.Entities.Enums;

namespace OnlineShop.Api.Interfaces;

public interface IAccountTokenService
{
    // returns the raw token or null when the hourly limit is reached
    Task<string?> CreateAsync(int userId, EmailTokenPurpose purpose);

    // returns the user id when the token is valid and uses it up
    Task<int?> ConsumeAsync(string rawToken, EmailTokenPurpose purpose);
}

public interface IAccountMailService
{
    Task SendConfirmationAsync(int userId);
    Task SendPasswordResetAsync(int userId);
}