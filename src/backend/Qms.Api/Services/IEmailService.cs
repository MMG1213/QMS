namespace Qms.Api.Services;

public interface IEmailService
{
    Task SendEmailAsync(
        String to,
        String Subject,
        String Body
    );
}