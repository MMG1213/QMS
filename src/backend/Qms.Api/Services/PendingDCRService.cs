
using System.Security.Claims;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs;
using Qms.Api.Models;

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
        // Identify the logged-in user from the JWT.
        var userIdClaim = _httpContextAccessor.HttpContext?
            .User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var currentUserId))
        {
            throw new UnauthorizedAccessException(
                "Unable to identify the logged-in user.");
        }

        // Confirm that the logged-in user is active.
        var currentUserExists = await _context.AppUsers
            .AnyAsync(u => u.Id == currentUserId && u.IsActive);

        if (!currentUserExists)
        {
            throw new UnauthorizedAccessException(
                "The logged-in user is inactive or does not exist.");
        }

        var result = new List<DCRPendingDto>();

        // ----------------------------------------------------
        // 1. GET PENDING DCRs ASSIGNED TO THE CURRENT USER
        // ----------------------------------------------------

        var pendingStages = await _context.WorkflowStages
            .Where(stage =>
                stage.ApproverId == currentUserId &&
                stage.Status == "InProgress" &&
                stage.WorkFlowInstance != null &&
                stage.WorkFlowInstance.Status == "InProgress" &&
                stage.WorkFlowInstance.DCRRequest != null &&
                (stage.WorkFlowInstance.DCRRequest.Status == "Submitted" ||
                 stage.WorkFlowInstance.DCRRequest.Status == "InProgress") &&

                // All previous stages must be approved.
                !_context.WorkflowStages.Any(previousStage =>
                    previousStage.WorkflowInstanceId ==
                        stage.WorkflowInstanceId &&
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
            .OrderBy(stage =>
                stage.WorkFlowInstance!.DCRRequest!.RequestDate)
            .ToListAsync();

        var pendingDCRIds = new HashSet<int>();

        foreach (var stage in pendingStages)
        {
            var dcr = stage.WorkFlowInstance?.DCRRequest;

            if (dcr == null)
                continue;

            // Prevent duplicate DCR rows.
            if (!pendingDCRIds.Add(dcr.Id))
                continue;

            var history = await GetApprovalHistoryAsync(
                stage.WorkflowInstanceId);

            var requiresManualApprovalDate =
                await RequiresManualApprovalDateAsync(
                    stage.WorkflowInstanceId,
                    dcr.DepartmentId);

            result.Add(BuildDCRDto(
                dcr,
                stage,
                history,
                "Pending",
                true,
                requiresManualApprovalDate));
        }

        // ----------------------------------------------------
        // 2. GET DCRs PREVIOUSLY ACTIONED BY CURRENT USER
        // ----------------------------------------------------

        var actionedActions = await _context.WorkflowActions
            .Where(action =>
                action.ActionByUserId == currentUserId &&
                (action.Action == "Approved" ||
                 action.Action == "Rejected") &&
                action.WorkflowStage != null &&
                action.WorkflowStage.WorkFlowInstance != null)
            .Include(action => action.ActionByUser)
            .Include(action => action.WorkflowStage)
                .ThenInclude(stage => stage!.DepartmentApprovalLevel)
            .Include(action => action.WorkflowStage)
                .ThenInclude(stage => stage!.WorkFlowInstance)
                    .ThenInclude(workflow => workflow!.DCRRequest)
                        .ThenInclude(dcr => dcr!.Department)
            .Include(action => action.WorkflowStage)
                .ThenInclude(stage => stage!.WorkFlowInstance)
                    .ThenInclude(workflow => workflow!.DCRRequest)
                        .ThenInclude(dcr => dcr!.DocumentType)
            .Include(action => action.WorkflowStage)
                .ThenInclude(stage => stage!.WorkFlowInstance)
                    .ThenInclude(workflow => workflow!.DCRRequest)
                        .ThenInclude(dcr => dcr!.CreatedByUser)
            .OrderByDescending(action => action.ActionAt)
            .ThenByDescending(action => action.Id)
            .ToListAsync();

        // Group actions by DCR.
        // The latest action by this user determines the displayed status.
        var actionedGroups = actionedActions
            .Where(action =>
                action.WorkflowStage?.WorkFlowInstance?.DCRRequest != null)
            .GroupBy(action =>
                action.WorkflowStage!.WorkFlowInstance!.DCRRequestId);

        foreach (var group in actionedGroups)
        {
            // If the DCR is currently pending for this user,
            // it has already been added above.
            if (pendingDCRIds.Contains(group.Key))
                continue;

            var latestAction = group
                .OrderByDescending(action => action.ActionAt)
                .ThenByDescending(action => action.Id)
                .First();

            var stage = latestAction.WorkflowStage;
            var workflow = stage?.WorkFlowInstance;
            var dcr = workflow?.DCRRequest;

            if (stage == null || workflow == null || dcr == null)
                continue;

            var history = await GetApprovalHistoryAsync(workflow.Id);

            var requiresManualApprovalDate =
                await RequiresManualApprovalDateAsync(
                    workflow.Id,
                    dcr.DepartmentId);

            result.Add(BuildDCRDto(
                dcr,
                stage,
                history,
                latestAction.Action,
                false,
                requiresManualApprovalDate));
        }

        // Pending requests first, followed by actioned requests.
        return result
            .OrderBy(dcr => dcr.CanTakeAction ? 0 : 1)
            .ThenByDescending(dcr => dcr.RequestDate)
            .ThenBy(dcr => dcr.ReferenceNumber)
            .ToList();
    }

    // --------------------------------------------------------
    // CHECK WHETHER THE WORKFLOW HAS A DEPARTMENT HEAD STAGE
    // --------------------------------------------------------

    private async Task<bool> RequiresManualApprovalDateAsync(
        int workflowInstanceId,
        int departmentId)
    {
        // Get the configured Department Head's AppUser.Id.
        var departmentHeadUserId = await _context.QMSDepartments
            .Where(department =>
                department.DepartmentId == departmentId)
            .Select(department => department.DepartmentHeadUserId)
            .FirstOrDefaultAsync();

        // No configured Department Head means there cannot be
        // a matching Department Head approval stage.
        if (!departmentHeadUserId.HasValue)
            return true;

        // Check whether this workflow contains a Department stage
        // assigned to the configured Department Head.
        var hasDepartmentHeadStage = await _context.WorkflowStages
            .AnyAsync(stage =>
                stage.WorkflowInstanceId == workflowInstanceId &&
                stage.ApproverId == departmentHeadUserId.Value &&
                stage.DepartmentApprovalLevel != null &&
                stage.DepartmentApprovalLevel.ApprovalType == "Department");

        return !hasDepartmentHeadStage;
    }

    // --------------------------------------------------------
    // GET COMPLETE APPROVAL HISTORY FOR A WORKFLOW
    // --------------------------------------------------------

    private async Task<List<DCRApprovalHistoryDto>>
        GetApprovalHistoryAsync(int workflowInstanceId)
    {
        var actions = await _context.WorkflowActions
            .Where(action =>
                action.WorkflowStage != null &&
                action.WorkflowStage.WorkflowInstanceId ==
                    workflowInstanceId)
            .Include(action => action.ActionByUser)
            .Include(action => action.WorkflowStage)
            .OrderBy(action => action.ActionAt)
            .ThenBy(action => action.Id)
            .ToListAsync();

        return actions.Select(action =>
            new DCRApprovalHistoryDto
            {
                StageOrder = action.WorkflowStage!.StageOrder,
                ApproverName =
                    action.ActionByUser?.FullName ?? string.Empty,
                Action = action.Action,
                Comments = action.Comments,
                ActionAt = action.ActionAt
            })
            .ToList();
    }

    // --------------------------------------------------------
    // MAP DCR ENTITY TO RESPONSE DTO
    // --------------------------------------------------------

    private static DCRPendingDto BuildDCRDto(
        DCRRequest dcr,
        WorkflowStage stage,
        List<DCRApprovalHistoryDto> history,
        string status,
        bool canTakeAction,
        bool requiresManualApprovalDate)
    {
        return new DCRPendingDto
        {
            DCRRequestId = dcr.Id,
            ReferenceNumber = dcr.ReferenceNumber,
            RequestDate = dcr.RequestDate,

            EmployeeName =
                dcr.CreatedByUser?.FullName ?? string.Empty,

            DepartmentName =
                dcr.Department?.DepartmentName ?? string.Empty,

            RequestType = dcr.RequestType,

            DocumentTypeName =
                dcr.DocumentType?.TypeName ?? string.Empty,

            Standard = dcr.Standard,

            DocumentNo = dcr.DocumentNo,
            DocumentTitle = dcr.DocumentTitle,

            CurrentRevisionNumber = dcr.CurrentRevisionNumber,
            NewRevisionNumber = dcr.NewRevisionNumber,

            EffectiveDateofImplementation =
                dcr.EffectiveDateofImplementation,

            ProcessOwnerName = dcr.ProcessOwnerName,
            ApprovalDate = dcr.ApprovalDate,

            RequiresManualApprovalDate =
                requiresManualApprovalDate,

            DescriptionBeforechange =
                dcr.DescriptionBeforechange,

            DescriptionAfterchange =
                dcr.DescriptionAfterchange,

            Reasonforchange = dcr.Reasonforchange,

            HasAttachment =
                !string.IsNullOrWhiteSpace(dcr.AttachmentPath),

            AttachmentFileName =
                !string.IsNullOrWhiteSpace(dcr.AttachmentPath)
                    ? Path.GetFileName(dcr.AttachmentPath)
                    : null,

            CurrentStageOrder = stage.StageOrder,

            CurrentApprovalType =
                stage.DepartmentApprovalLevel?.ApprovalType
                ?? string.Empty,

            Status = status,
            CanTakeAction = canTakeAction,

            ApprovalHistory = history
        };
    }
}
