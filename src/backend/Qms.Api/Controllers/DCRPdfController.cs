
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qms.Api.Services;

namespace Qms.Api.Controllers;

[ApiController]
[Route("api/DCRPending")]
[Authorize]
public class DCRPdfController : ControllerBase
{
    private readonly DCRPdfService _pdfService;

    public DCRPdfController(DCRPdfService pdfService)
    {
        _pdfService = pdfService;
    }

    [HttpGet("{dcrRequestId:int}/pdf")]
    public async Task<IActionResult> DownloadDCRPdf(
        int dcrRequestId)
    {
        try
        {
            string? userIdClaim = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid user identity."
                });
            }

            byte[] pdf = await _pdfService.GeneratePdfAsync(
                dcrRequestId,
                userId);

            return File(
                pdf,
                "application/pdf",
                $"DCR-{dcrRequestId}.pdf");
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                success = false,
                message = ex.Message
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new
            {
                success = false,
                message = ex.Message
            });
        }
    }
}
