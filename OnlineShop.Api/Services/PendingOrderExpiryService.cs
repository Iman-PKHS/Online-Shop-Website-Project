using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Api.Data;
using OnlineShop.Api.Entities.Enums;
using OnlineShop.Api.Helpers;
using OnlineShop.Api.Interfaces;

namespace OnlineShop.Api.Services;

public class PendingOrderExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly CheckoutSettings _settings;
    private readonly ILogger<PendingOrderExpiryService> _log;

    public PendingOrderExpiryService(
        IServiceScopeFactory scopes,
        IOptions<CheckoutSettings> options,
        ILogger<PendingOrderExpiryService> log)
    {
        _scopes = scopes;
        _settings = options.Value;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(Math.Max(1, _settings.ExpiryCheckMinutes)));

        do
        {
            try
            {
                using var scope = _scopes.CreateScope();

                var lifecycle = scope.ServiceProvider
                    .GetRequiredService<IOrderLifecycleService>();
                var count = await lifecycle.ExpireOverdueAsync();

                if (count > 0)
                    _log.LogInformation("Expired {Count} pending orders", count);
            
                var db = scope.ServiceProvider
                        .GetRequiredService<AppDbContext>();

                    var cutoff = DateTime.UtcNow.AddDays(-7);

                    var deletedCount = await db.Users
                        .Where(u => !u.EmailConfirmed
                                && u.CreatedAt < cutoff
                                && u.Role == UserRole.Customer
                                && !u.Orders.Any())
                        .ExecuteDeleteAsync(stoppingToken);

                    if (deletedCount > 0)
                        _log.LogInformation(
                            "Deleted {Count} unconfirmed customer accounts",
                            deletedCount);

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Pending order expiry run failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));

    }
}