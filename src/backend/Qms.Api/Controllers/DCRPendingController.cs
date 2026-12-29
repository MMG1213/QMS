
using System.Security.Claims;
using System.IO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.Services;

namespace Qms.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class DCRPendingController : ControllerBase
{
    private readonly IPendingDCRService _pendingDCRService;
    private readonly QmsDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public DCRPendingController(
        IPendingDCRService pendingDCRService,
        QmsDbContext context,
        IWebHostEnvironment environment)
    {
        _pendingDCRService = pendingDCRService;
        _context = context;
        _environment = environment;
    }

    // GET: api/DCRPending
    // Get pending DCRs for the logged-in approver.
    [HttpGet]
    public async Task<IActionResult> GetPendingDCRs()
    {
        Console.WriteLine("DCR PENDING CONTROLLER HIT");

        try
        {
            var pendingDCRs =
                await _pendingDCRService.GetPendingDCRsAsync();

            return Ok(new
            {
                success = true,
                count = pendingDCRs.Count,
                data = pendingDCRs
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

    // GET: api/DCRPending/{dcrRequestId}/attachment
    // Securely view or download a DCR attachment.
    [HttpGet("{dcrRequestId:int}/attachment")]
    public async Task<IActionResult> GetAttachment(int dcrRequestId)
    {
        // 1. Identify the logged-in user.
        var userIdClaim = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out int userId))
        {
            return Unauthorized(new
            {
                success = false,
                message = "Unable to identify the logged-in user."
            });
        }

        // 2. Find the DCR.
        var dcr = await _context.DCRRequests
            .FirstOrDefaultAsync(d => d.Id == dcrRequestId);

        if (dcr == null)
        {
            return NotFound(new
            {
                success = false,
                message = "DCR request not found."
            });
        }

        // 3. Check whether the user created this DCR.
        bool isCreator = dcr.CreatedByUserId == userId;

        // 4. Get the workflow ID separately.
        // WorkFlowInstance does not have a WorkflowStages collection.
        var workflowId = await _context.WorkFlowInstances
            .Where(w => w.DCRRequestId == dcrRequestId)
            .Select(w => (int?)w.Id)
            .FirstOrDefaultAsync();

        // 5. Check whether the user is assigned to any stage
        // of this DCR workflow.
        bool isAssignedApprover = false;

        if (workflowId.HasValue)
        {
            isAssignedApprover = await _context.WorkflowStages
                .AnyAsync(stage =>
                    stage.WorkflowInstanceId == workflowId.Value &&
                    stage.ApproverId == userId);
        }

        // 6. Only the creator or an assigned approver can access.
        if (!isCreator && !isAssignedApprover)
        {
            return Forbid();
        }

        // 7. Check whether an attachment exists.
        if (string.IsNullOrWhiteSpace(dcr.AttachmentPath))
        {
            return NotFound(new
            {
                success = false,
                message = "No attachment is available for this DCR."
            });
        }

        // 8. Build the physical file path.
        string attachmentRoot = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "DCRAttachments"));

        string fullPath = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                dcr.AttachmentPath));

        // 9. Prevent access outside the attachment folder.
        string allowedPrefix =
            attachmentRoot.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(
            allowedPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                success = false,
                message = "Invalid attachment path."
            });
        }

        // 10. Check whether the file physically exists.
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new
            {
                success = false,
                message = "Attachment file not found."
            });
        }

        // 11. Determine the file type.
        string extension =
            Path.GetExtension(fullPath).ToLowerInvariant();

        string contentType = extension switch
        {
            ".pdf" => "application/pdf",

            ".xls" =>
                "application/vnd.ms-excel",

            ".xlsx" =>
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",

            _ => string.Empty
        };

        if (string.IsNullOrEmpty(contentType))
        {
            return BadRequest(new
            {
                success = false,
                message = "Unsupported attachment format."
            });
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        string fileName = Path.GetFileName(fullPath);

        // 12. PDFs open inline in the browser.
        if (extension == ".pdf")
        {
            Response.Headers.ContentDisposition =
                $"inline; filename=\"{fileName}\"";

            return PhysicalFile(
                fullPath,
                contentType,
                enableRangeProcessing: true);
        }

        // 13. Excel files are downloaded.
        return PhysicalFile(
            fullPath,
            contentType,
            fileName,
            enableRangeProcessing: true);
    }
}
