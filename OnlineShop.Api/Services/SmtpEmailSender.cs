using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using OnlineShop.Api.Helpers;
using OnlineShop.Api.Interfaces;

namespace OnlineShop.Api.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _s;
    public SmtpEmailSender(IOptions<EmailSettings> options) => _s = options.Value;

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        using var client = new SmtpClient(_s.SmtpHost, _s.SmtpPort)
        {
            EnableSsl = _s.UseSsl,
            Credentials = new NetworkCredential(_s.SmtpUser, _s.SmtpPassword)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(_s.FromAddress, _s.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(to);

        await client.SendMailAsync(message);
    }
}