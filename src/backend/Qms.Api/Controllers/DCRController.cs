
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qms.Api.DTOs;
using Qms.Api.Services;

namespace Qms.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class DCRController : ControllerBase
{
    private readonly IDCRService _dcrService;

    public DCRController(IDCRService dcrService)
    {
        _dcrService = dcrService;
    }

    // POST: api/DCR
   // POST: api/DCR
[HttpPost]
[Consumes("multipart/form-data")]
[RequestSizeLimit(55 * 1024 * 1024)]
[RequestFormLimits(MultipartBodyLengthLimit = 55 * 1024 * 1024)]
public async Task<IActionResult> CreateDCR(
    [FromForm] DCRCreateDto request)
    {
        try
        {
            var referenceNumber =
                await _dcrService.CreateDCRAsync(request);

            return Ok(new
            {
                success = true,
                message = "DCR submitted successfully.",
                referenceNumber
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
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
    }
}
