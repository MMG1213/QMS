
using System.Security.Claims;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs;

namespace Qms.Api.Services;

public class PendingDCRService : IPendingDCRService
{
    private readonly QmsDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PendingDCRService(
        QmsDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<List<DCRPendingDto>> GetPendingDCRsAsync()
    {
        Console.WriteLine("\n========== PENDING DCR DEBUG START ==========");

        // Get the logged-in user's database ID from the JWT.
        var userIdClaim = _httpContextAccessor.HttpContext?
            .User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        Console.WriteLine($"JWT User ID Claim: {userIdClaim}");

        if (!int.TryParse(userIdClaim, out var currentUserId))
        {
            Console.WriteLine("ERROR: Unable to identify logged-in user.");

            throw new UnauthorizedAccessException(
                "Unable to identify the logged-in user.");
        }

        Console.WriteLine($"Logged-in AppUser ID: {currentUserId}");

        // Confirm that the logged-in user is active.
        var currentUserExists = await _context.AppUsers
            .AnyAsync(u => u.Id == currentUserId && u.IsActive);

        Console.WriteLine($"Active user exists: {currentUserExists}");

        if (!currentUserExists)
        {
            Console.WriteLine("ERROR: User is inactive or does not exist.");

            throw new UnauthorizedAccessException(
                "The logged-in user is inactive or does not exist.");
        }

        // Debug: Display all workflow stages assigned to this user.
        var assignedStages = await _context.WorkflowStages
            .Where(stage => stage.ApproverId == currentUserId)
            .Select(stage => new
            {
                stage.Id,
                stage.WorkflowInstanceId,
                stage.StageOrder,
                stage.ApproverId,
                stage.Status
            })
            .ToListAsync();

        Console.WriteLine("----- STAGES ASSIGNED TO CURRENT USER -----");

        foreach (var assignedStage in assignedStages)
        {
            Console.WriteLine(
                $"Stage ID: {assignedStage.Id}, " +
                $"Workflow ID: {assignedStage.WorkflowInstanceId}, " +
                $"Stage Order: {assignedStage.StageOrder}, " +
                $"Approver ID: {assignedStage.ApproverId}, " +
                $"Status: {assignedStage.Status}");
        }

        Console.WriteLine(
            $"Total assigned stages: {assignedStages.Count}");

        // Get only stages which are currently ready for this approver.
        var pendingStages = await _context.WorkflowStages
            .Where(stage =>
                stage.ApproverId == currentUserId &&
                stage.Status == "InProgress" &&
                stage.WorkFlowInstance != null &&
                stage.WorkFlowInstance.Status == "InProgress" &&
                stage.WorkFlowInstance.DCRRequest != null &&
                (stage.WorkFlowInstance.DCRRequest.Status == "Submitted" ||
                 stage.WorkFlowInstance.DCRRequest.Status == "InProgress") &&

                !_context.WorkflowStages.Any(previousStage =>
                    previousStage.WorkflowInstanceId == stage.WorkflowInstanceId &&
                    previousStage.Status != "Approved" &&
                    previousStage.StageOrder < stage.StageOrder))
            .Include(stage => stage.WorkFlowInstance)
                .ThenInclude(workflow => workflow!.DCRRequest)
                    .ThenInclude(dcr => dcr!.Department)
            .Include(stage => stage.WorkFlowInstance)
                .ThenInclude(workflow => workflow!.DCRRequest)
                    .ThenInclude(dcr => dcr!.DocumentType)
            .Include(stage => stage.WorkFlowInstance)
                .ThenInclude(workflow => workflow!.DCRRequest)
                    .ThenInclude(dcr => dcr!.CreatedByUser)
            .Include(stage => stage.DepartmentApprovalLevel)
            .OrderBy(stage => stage.WorkFlowInstance!.DCRRequest!.RequestDate)
            .ToListAsync();

        Console.WriteLine("----- PENDING STAGES RESULT -----");
        Console.WriteLine($"Pending stages found: {pendingStages.Count}");

        foreach (var stage in pendingStages)
        {
            Console.WriteLine(
                $"Stage ID: {stage.Id}, " +
                $"Workflow ID: {stage.WorkflowInstanceId}, " +
                $"Stage Order: {stage.StageOrder}, " +
                $"Approver ID: {stage.ApproverId}, " +
                $"Status: {stage.Status}, " +
                $"DCR ID: {stage.WorkFlowInstance?.DCRRequest?.Id}, " +
                $"DCR Reference: {stage.WorkFlowInstance?.DCRRequest?.ReferenceNumber}");
        }

        var result = new List<DCRPendingDto>();

        foreach (var stage in pendingStages)
        {
            var dcr = stage.WorkFlowInstance!.DCRRequest!;

            // Get all approval actions recorded for this workflow.
            var previousActions = await _context.WorkflowActions
                .Where(action =>
                    action.WorkflowStage != null &&
                    action.WorkflowStage.WorkflowInstanceId ==
                    stage.WorkflowInstanceId)
                .Include(action => action.ActionByUser)
                .Include(action => action.WorkflowStage)
                .OrderBy(action => action.ActionAt)
                .ToListAsync();

            var approvalHistory = previousActions
                .Select(action => new DCRApprovalHistoryDto
                {
                    StageOrder = action.WorkflowStage!.StageOrder,
                    ApproverName = action.ActionByUser!.FullName,
                    Action = action.Action,
                    Comments = action.Comments,
                    ActionAt = action.ActionAt
                })
                .ToList();

            result.Add(new DCRPendingDto
            {
                DCRRequestId = dcr.Id,
                ReferenceNumber = dcr.ReferenceNumber,
                RequestDate = dcr.RequestDate,

                EmployeeName = dcr.CreatedByUser?.FullName ?? string.Empty,
                DepartmentName = dcr.Department?.DepartmentName ?? string.Empty,

                RequestType = dcr.RequestType,
                DocumentTypeName = dcr.DocumentType?.TypeName ?? string.Empty,

                Standard = dcr.Standard,

                DocumentNo = dcr.DocumentNo,
                DocumentTitle = dcr.DocumentTitle,

                CurrentRevisionNumber = dcr.CurrentRevisionNumber,
                NewRevisionNumber = dcr.NewRevisionNumber,

                EffectiveDateofImplementation =
                    dcr.EffectiveDateofImplementation,

                ProcessOwnerName = dcr.ProcessOwnerName,
                ApprovalDate = dcr.ApprovalDate,

                DescriptionBeforechange = dcr.DescriptionBeforechange,
                DescriptionAfterchange = dcr.DescriptionAfterchange,
                Reasonforchange = dcr.Reasonforchange,

                // Attachment details
                HasAttachment =
                    !string.IsNullOrWhiteSpace(dcr.AttachmentPath),

                AttachmentFileName =
                    !string.IsNullOrWhiteSpace(dcr.AttachmentPath)
                        ? Path.GetFileName(dcr.AttachmentPath)
                        : null,

                CurrentStageOrder = stage.StageOrder,

                CurrentApprovalType =
                    stage.DepartmentApprovalLevel?.ApprovalType ?? string.Empty,

                ApprovalHistory = approvalHistory
            });
        }

        Console.WriteLine($"Final DCR count returned: {result.Count}");
        Console.WriteLine("========== PENDING DCR DEBUG END ==========\n");

        return result;
    }
}
