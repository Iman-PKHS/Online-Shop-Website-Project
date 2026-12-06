using OnlineShop.Api.Interfaces;

namespace OnlineShop.Api.Services;

public class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _log;
    public LogEmailSender(ILogger<LogEmailSender> log) => _log = log;

    public Task SendAsync(string to, string subject, string htmlBody)
    {
        _log.LogWarning("DEV EMAIL to {To} | {Subject} | {Body}", to, subject, htmlBody);
        return Task.CompletedTask;
    }
}