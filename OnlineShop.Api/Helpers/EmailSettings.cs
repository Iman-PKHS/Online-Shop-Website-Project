namespace OnlineShop.Api.Helpers;

public class EmailSettings
{
    public string Provider { get; set; } = "Log";
    public string FrontendBaseUrl { get; set; } = "https://localhost:5173";
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string SmtpUser { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
    public double ConfirmHours { get; set; } = 24;
    public double ResetHours { get; set; } = 1;
    public int MaxPerHour { get; set; } = 3;
}