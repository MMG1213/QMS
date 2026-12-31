
using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs;
using Qms.Api.Models;
using Qms.Api.Services.Interfaces;

namespace Qms.Api.Services;

public class WorkflowApprovalService : IWorkflowApprovalService
{
    private readonly QmsDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IEmailService _emailService;
    private readonly ILogger<WorkflowApprovalService> _logger;

    public WorkflowApprovalService(
        QmsDbContext context,
        IHttpContextAccessor httpContextAccessor,
        IEmailService emailService,
        ILogger<WorkflowApprovalService> logger)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task ApproveOrRejectAsync(
        int dcrRequestId,
        DCRApprovalDto request)
    {
        // 1. Identify the logged-in approver.
        var userIdClaim = _httpContextAccessor.HttpContext?
            .User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException(
                "Invalid user identity.");
        }

        // 2. Validate the requested action.
        string action = request.Action.Trim();

        if (!string.Equals(action, "Approved",
                StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(action, "Rejected",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Action must be Approved or Rejected.");
        }

        action = action.Equals(
            "Approved",
            StringComparison.OrdinalIgnoreCase)
                ? "Approved"
                : "Rejected";

        if (action == "Rejected" &&
            string.IsNullOrWhiteSpace(request.Comments))
        {
            throw new InvalidOperationException(
                "A rejection reason is required.");
        }

        // 3. Start transaction.
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            DateTime indiaTime =
                TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                    DateTime.UtcNow,
                    "India Standard Time");

            DateOnly indiaDate =
                DateOnly.FromDateTime(indiaTime);

            // 4. Retrieve active logged-in approver.
            var approver = await _context.AppUsers
                .FirstOrDefaultAsync(u =>
                    u.Id == userId &&
                    u.IsActive);

            if (approver == null)
            {
                throw new UnauthorizedAccessException(
                    "Approver not found or inactive.");
            }

            // 5. Retrieve DCR.
            var dcr = await _context.DCRRequests
                .FirstOrDefaultAsync(d => d.Id == dcrRequestId);

            if (dcr == null)
            {
                throw new KeyNotFoundException(
                    "DCR request not found.");
            }

            if (dcr.Status != "Submitted" &&
                dcr.Status != "InProgress")
            {
                throw new InvalidOperationException(
                    "This DCR is no longer awaiting approval.");
            }

            // 6. Retrieve configured Department Head.
            int? departmentHeadUserId =
                await _context.QMSDepartments
                    .AsNoTracking()
                    .Where(d =>
                        d.DepartmentId == dcr.DepartmentId)
                    .Select(d => d.DepartmentHeadUserId)
                    .FirstOrDefaultAsync();

            // 7. Retrieve workflow instance.
            var workflow = await _context.WorkFlowInstances
                .FirstOrDefaultAsync(w =>
                    w.DCRRequestId == dcrRequestId);

            if (workflow == null)
            {
                throw new InvalidOperationException(
                    "Workflow instance not found.");
            }

            if (workflow.Status != "InProgress")
            {
                throw new InvalidOperationException(
                    "This workflow is already completed.");
            }

            // 8. Retrieve workflow stages in sequence.
            var stages = await _context.WorkflowStages
                .Include(s => s.DepartmentApprovalLevel)
                    .ThenInclude(level =>
                        level!.DepartmentApprovalMapping)
                .Where(s => s.WorkflowInstanceId == workflow.Id)
                .OrderBy(s => s.StageOrder)
                .ToListAsync();

            if (stages.Count == 0)
            {
                throw new InvalidOperationException(
                    "No workflow stages were found.");
            }

            // 9. Find the currently active stage.
            var activeStages = stages
                .Where(s => s.Status == "InProgress")
                .ToList();

            if (activeStages.Count != 1)
            {
                throw new InvalidOperationException(
                    "Workflow must have exactly one active approval stage.");
            }

            var currentStage = activeStages[0];

            // Ensure all previous stages have been approved.
            bool previousStageNotApproved = stages.Any(s =>
                s.StageOrder < currentStage.StageOrder &&
                s.Status != "Approved");

            if (previousStageNotApproved)
            {
                throw new InvalidOperationException(
                    "Previous approval stages are not completed.");
            }

            // 10. Verify assigned approver.
            if (currentStage.ApproverId != approver.Id)
            {
                throw new UnauthorizedAccessException(
                    "You are not the assigned approver for the current stage.");
            }

            // 11. Identify the current approval type.
            string approvalType =
                currentStage.DepartmentApprovalLevel?.ApprovalType
                ?? string.Empty;

            bool isQmsFinalStage =
                string.Equals(
                    approvalType,
                    "QMSFinal",
                    StringComparison.OrdinalIgnoreCase);

            bool isDepartmentStage =
                string.Equals(
                    approvalType,
                    "Department",
                    StringComparison.OrdinalIgnoreCase);

            // 12. Identify the configured Department Head.
            bool isCorrectDepartmentHead =
                isDepartmentStage &&
                departmentHeadUserId.HasValue &&
                currentStage.ApproverId == departmentHeadUserId.Value;

            // Check whether the configured Department Head
            // exists anywhere in the workflow stages.
            bool hasDepartmentHeadStage =
                departmentHeadUserId.HasValue &&
                stages.Any(s =>
                    string.Equals(
                        s.DepartmentApprovalLevel?.ApprovalType,
                        "Department",
                        StringComparison.OrdinalIgnoreCase) &&
                    s.ApproverId == departmentHeadUserId.Value);

            // 13. Find the next pending stage.
            var nextStage = stages
                .Where(s =>
                    s.StageOrder > currentStage.StageOrder &&
                    s.Status == "Pending")
                .OrderBy(s => s.StageOrder)
                .FirstOrDefault();

            // 14. Validate Effective Date and Approval Date.
            if (isQmsFinalStage)
            {
                // QMSFinal must be the last approval stage.
                if (nextStage != null)
                {
                    throw new InvalidOperationException(
                        "QMS Final approval must be the last workflow stage.");
                }

                // Effective Date is mandatory for QMS Final approval.
                if (action == "Approved" &&
                    !request.EffectiveDateofImplementation.HasValue)
                {
                    throw new InvalidOperationException(
                        "Effective Date of Implementation is required for QMS Final approval.");
                }

                if (action == "Approved")
                {
                    if (!hasDepartmentHeadStage &&
                        !request.ApprovalDate.HasValue)
                    {
                        throw new InvalidOperationException(
                            "Approval Date is required for QMS Final approval because no Department Head approval stage exists.");
                    }

                    if (hasDepartmentHeadStage &&
                        !dcr.ApprovalDate.HasValue)
                    {
                        throw new InvalidOperationException(
                            "Department Head Approval Date is missing. Please verify the Department Head approval workflow.");
                    }

                    if (hasDepartmentHeadStage &&
                        request.ApprovalDate.HasValue)
                    {
                        throw new InvalidOperationException(
                            "Approval Date has already been handled by the Department Head approval stage.");
                    }
                }
            }
            else
            {
                // Other approval stages must not submit these dates.
                if (request.EffectiveDateofImplementation.HasValue)
                {
                    throw new InvalidOperationException(
                        "Only QMS Final approval can provide the Effective Date of Implementation.");
                }

                if (request.ApprovalDate.HasValue)
                {
                    throw new InvalidOperationException(
                        "Only QMS Final approval can manually provide the Approval Date.");
                }

                // The final workflow stage must be QMSFinal.
                if (action == "Approved" && nextStage == null)
                {
                    throw new InvalidOperationException(
                        "The last workflow stage must be QMS Final approval.");
                }
            }

            // 15. Update current workflow stage.
            currentStage.Status = action;
            currentStage.ActionTakenAt = indiaTime;

            // 16. Record approval/rejection history.
            var workflowAction = new WorkflowAction
            {
                WorkflowStageId = currentStage.Id,
                ActionByUserId = approver.Id,
                Action = action,
                Comments = string.IsNullOrWhiteSpace(request.Comments)
                    ? null
                    : request.Comments.Trim(),
                ActionAt = indiaTime
            };

            _context.WorkflowActions.Add(workflowAction);

            // 17. Handle rejection.
            if (action == "Rejected")
            {
                dcr.Status = "Rejected";
                dcr.RejectionReason = request.Comments!.Trim();
                dcr.UpdatedAt = indiaTime;

                workflow.Status = "Rejected";
                workflow.CompletedAt = indiaTime;

                // Skip all remaining pending stages.
                foreach (var stage in stages.Where(s =>
                    s.StageOrder > currentStage.StageOrder &&
                    s.Status == "Pending"))
                {
                    stage.Status = "Skipped";
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Send rejection notification after database commit.
                await SendNotificationSafelyAsync(
                    dcr.CreatedByUserId,
                    $"DCR Rejected - {dcr.ReferenceNumber}",
                    $"""
                    Your Document Change Request has been rejected.

                    DCR Reference: {dcr.ReferenceNumber}
                    Document Number: {dcr.DocumentNo}
                    Document Title: {dcr.DocumentTitle}
                    Rejected By: {approver.FullName}
                    Rejection Reason: {dcr.RejectionReason}

                    Please log in to the QMS application for details.
                    """);

                return;
            }

            // 18. Automatically save Approval Date when
            // the configured Department Head approves.
            if (isCorrectDepartmentHead &&
                dcr.ApprovalDate == null)
            {
                dcr.ApprovalDate = indiaDate;
            }

            // If no Department Head stage exists,
            // QMS Final manually supplies Approval Date.
            if (isQmsFinalStage &&
                !hasDepartmentHeadStage)
            {
                dcr.ApprovalDate = request.ApprovalDate!.Value;
            }

            // 19. Save Effective Date only for QMS Final approval.
            if (isQmsFinalStage)
            {
                dcr.EffectiveDateofImplementation =
                    request.EffectiveDateofImplementation!.Value;
            }

            // 20. Activate the next approval stage if one exists.
            if (nextStage != null)
            {
                nextStage.Status = "InProgress";

                dcr.Status = "InProgress";
                dcr.UpdatedAt = indiaTime;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Notify the next approver after database commit.
                await SendNotificationSafelyAsync(
                    nextStage.ApproverId,
                    $"DCR Approval Required - {dcr.ReferenceNumber}",
                    $"""
                    A Document Change Request is awaiting your approval.

                    DCR Reference: {dcr.ReferenceNumber}
                    Document Number: {dcr.DocumentNo}
                    Document Title: {dcr.DocumentTitle}
                    Submitted By: {approver.FullName}

                    Please log in to the QMS application to review and approve the request.
                    """);

                return;
            }

            // 21. All approval stages are complete.
            // Perform the final document operation.
            await FinalizeDCRAsync(dcr, indiaTime);

            // 22. Complete workflow and DCR.
            dcr.Status = "Approved";
            dcr.FinalizedAt = indiaTime;
            dcr.UpdatedAt = indiaTime;

            workflow.Status = "Completed";
            workflow.CompletedAt = indiaTime;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Notify the DCR creator after final approval.
            await SendNotificationSafelyAsync(
                dcr.CreatedByUserId,
                $"DCR Finally Approved - {dcr.ReferenceNumber}",
                $"""
                Your Document Change Request has received final QMS approval.

                DCR Reference: {dcr.ReferenceNumber}
                Document Number: {dcr.DocumentNo}
                Document Title: {dcr.DocumentTitle}
                Final Approved By: {approver.FullName}
                Approval Date: {dcr.ApprovalDate?.ToString("dd-MM-yyyy") ?? "Not available"}
                Effective Date: {dcr.EffectiveDateofImplementation?.ToString("dd-MM-yyyy") ?? "Not applicable"}

                The document has been finalized in the QMS application.
                """);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<BulkDCRApprovalResultDto>> BulkApproveAsync(
        BulkDCRApprovalDto request)
    {
        if (request.Requests == null || request.Requests.Count == 0)
        {
            throw new InvalidOperationException(
                "Please select at least one DCR for bulk approval.");
        }

        if (request.Requests.Any(r => r.DcrRequestId <= 0))
        {
            throw new InvalidOperationException(
                "One or more selected DCR IDs are invalid.");
        }

        if (request.Requests
            .GroupBy(r => r.DcrRequestId)
            .Any(g => g.Count() > 1))
        {
            throw new InvalidOperationException(
                "Duplicate DCR requests were submitted.");
        }

        var results = new List<BulkDCRApprovalResultDto>();

        foreach (var item in request.Requests)
        {
            try
            {
                var approvalRequest = new DCRApprovalDto
                {
                    Action = "Approved",
                    Comments = null,
                    EffectiveDateofImplementation =
                        item.EffectiveDateofImplementation,

                    // Pass manual Approval Date when supplied.
                    ApprovalDate = item.ApprovalDate
                };

                // Reuse the existing approval workflow.
                // Each DCR gets its own transaction and validation.
                await ApproveOrRejectAsync(
                    item.DcrRequestId,
                    approvalRequest);

                results.Add(new BulkDCRApprovalResultDto
                {
                    DcrRequestId = item.DcrRequestId,
                    Success = true,
                    Message = "DCR approved successfully."
                });
            }
            catch (KeyNotFoundException ex)
            {
                results.Add(new BulkDCRApprovalResultDto
                {
                    DcrRequestId = item.DcrRequestId,
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                results.Add(new BulkDCRApprovalResultDto
                {
                    DcrRequestId = item.DcrRequestId,
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                results.Add(new BulkDCRApprovalResultDto
                {
                    DcrRequestId = item.DcrRequestId,
                    Success = false,
                    Message = ex.Message
                });
            }
            catch (Exception)
            {
                results.Add(new BulkDCRApprovalResultDto
                {
                    DcrRequestId = item.DcrRequestId,
                    Success = false,
                    Message = "An unexpected error occurred while approving this DCR."
                });
            }
        }

        return results;
    }

    private async Task SendNotificationSafelyAsync(
        int recipientUserId,
        string subject,
        string body)
    {
        try
        {
            string? email = await _context.AppUsers
                .AsNoTracking()
                .Where(u =>
                    u.Id == recipientUserId &&
                    u.IsActive)
                .Select(u => u.Email)
                .FirstOrDefaultAsync();

            if (string.IsNullOrWhiteSpace(email))
            {
                _logger.LogWarning(
                    "Email notification skipped. No email configured for user {UserId}.",
                    recipientUserId);

                return;
            }

            await _emailService.SendEmailAsync(
                email,
                subject,
                body);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send DCR email notification to user {UserId}.",
                recipientUserId);
        }
    }

    private async Task FinalizeDCRAsync(
        DCRRequest dcr,
        DateTime indiaTime)
    {
        // ADDITION
        if (dcr.RequestType == "Addition")
        {
            if (string.IsNullOrWhiteSpace(dcr.DocumentNo) ||
                string.IsNullOrWhiteSpace(dcr.DocumentTitle))
            {
                throw new InvalidOperationException(
                    "Document number and title are required.");
            }

            if (string.IsNullOrWhiteSpace(dcr.Standard))
            {
                throw new InvalidOperationException(
                    "Standard is required for document addition.");
            }

            bool documentExists = await _context.Documents
                .AnyAsync(d => d.DocumentNo == dcr.DocumentNo);

            if (documentExists)
            {
                throw new InvalidOperationException(
                    "This document number already exists.");
            }

            var document = new Document
            {
                DocumentNo = dcr.DocumentNo,
                Title = dcr.DocumentTitle,
                DocumentTypeId = dcr.DocumentTypeId,
                DepartmentId = dcr.DepartmentId,
                Standard = dcr.Standard.Trim(),
                RetentionPeriod = null,
                Status = "Active",
                ObseleteDate = null
            };

            _context.Documents.Add(document);

            await _context.SaveChangesAsync();

            var initialRevision = new DocumentRevision
            {
                DocumentId = document.DocumentId,
                RevisionNumber = dcr.NewRevisionNumber ?? 0,
                PageCount = 0,
                RevisionDate = indiaTime
            };

            _context.DocumentRevisions.Add(initialRevision);

            dcr.DocumentId = document.DocumentId;
        }

        // REVISION
        else if (dcr.RequestType == "Revision")
        {
            if (!dcr.DocumentId.HasValue)
            {
                throw new InvalidOperationException(
                    "Document ID is missing for this revision.");
            }

            var document = await _context.Documents
                .Include(d => d.Revisions)
                .FirstOrDefaultAsync(d =>
                    d.DocumentId == dcr.DocumentId.Value);

            if (document == null)
            {
                throw new InvalidOperationException(
                    "Document not found.");
            }

            if (document.Status != "Active")
            {
                throw new InvalidOperationException(
                    "Cannot revise an obsolete document.");
            }

            int actualCurrentRevision = document.Revisions
                .Select(r => r.RevisionNumber)
                .DefaultIfEmpty(0)
                .Max();

            if (dcr.CurrentRevisionNumber != actualCurrentRevision)
            {
                throw new InvalidOperationException(
                    "The document revision has changed since this DCR was submitted. Please raise a new DCR using the latest revision.");
            }

            int newRevisionNumber =
                dcr.NewRevisionNumber ??
                (actualCurrentRevision + 1);

            if (newRevisionNumber != actualCurrentRevision + 1)
            {
                throw new InvalidOperationException(
                    "Invalid new revision number.");
            }

            var newRevision = new DocumentRevision
            {
                DocumentId = document.DocumentId,
                RevisionNumber = newRevisionNumber,
                PageCount = 0,
                RevisionDate = indiaTime
            };

            _context.DocumentRevisions.Add(newRevision);
        }

        // OBSOLETE
        else if (dcr.RequestType == "Obsolete")
        {
            if (!dcr.DocumentId.HasValue)
            {
                throw new InvalidOperationException(
                    "Document ID is missing for this obsolete request.");
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentId == dcr.DocumentId.Value);

            if (document == null)
            {
                throw new InvalidOperationException(
                    "Document not found.");
            }

            if (document.Status != "Active")
            {
                throw new InvalidOperationException(
                    "This document is already obsolete.");
            }

            document.Status = "Obsolete";

            document.ObseleteDate =
                DateOnly.FromDateTime(indiaTime);
        }
        else
        {
            throw new InvalidOperationException(
                "Invalid DCR request type.");
        }
    }
}
