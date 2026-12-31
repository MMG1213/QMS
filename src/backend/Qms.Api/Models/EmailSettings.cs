
namespace Qms.Api.Models;

public class EmailSettings
{
    public string FromEmail { get; set; } = string.Empty;

    public string FromDisplayName { get; set; } = string.Empty;

    public string SmtpServer { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public string SmtpUsername { get; set; } = string.Empty;

    public string SmtpPassword { get; set; } = string.Empty;

    public int SmtpMailTimeoutSeconds { get; set; } = 60;

    public int SmtpMailRetryCount { get; set; } = 5;

    public int SmtpMailRetryIntervalMinutes { get; set; } = 5;
}
