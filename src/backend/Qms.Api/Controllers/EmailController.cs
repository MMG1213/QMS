using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Qms.Api.Services;

namespace Qms.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmailTestController : ControllerBase
{
    private readonly IEmailService _emailService;
    private readonly IWebHostEnvironment _environment;

    public EmailTestController(
        IEmailService emailService,
        IWebHostEnvironment environment)
    {
        _emailService = emailService;
        _environment = environment;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendTestEmail(
        [FromBody] EmailTestRequest request)
    {
        // This endpoint is only for local development testing.
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        try
        {
            await _emailService.SendEmailAsync(
                request.To,
                "QMS SMTP Test Email",
                "Hello,\n\nThis is a test email from the Fujitec QMS application.\n\nIf you received this email, SMTP integration is working successfully.");

            return Ok(new
            {
                message = "Test email sent successfully."
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Failed to send test email.",
                error = ex.Message
            });
        }
    }
}

public class EmailTestRequest
{
    [Required]
    [EmailAddress]
    public string To { get; set; } = string.Empty;
}