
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
    private readonly IMyDCRRequestService _myDCRService;

    public DCRController(
        IDCRService dcrService,
        IMyDCRRequestService myDCRService)
    {
        _dcrService = dcrService;
        _myDCRService = myDCRService;
    }

    // GET: api/DCR/MyRequests
    [HttpGet("MyRequests")]
    public async Task<IActionResult> GetMyDCRs()
    {
        try
        {
            var myDCRs = await _myDCRService.GetMyDCRsAsync();

            return Ok(new
            {
                success = true,
                count = myDCRs.Count,
                data = myDCRs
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
