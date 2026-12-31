using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs;
using Qms.Api.Models;

namespace Qms.Api.Services;

public interface IMyDCRRequestService
{
    Task<List<MyDCRRequestDto>> GetMyDCRsAsync();
}

public class MyDCRRequestService : IMyDCRRequestService
{
    private readonly QmsDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public MyDCRRequestService(
        QmsDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<List<MyDCRRequestDto>> GetMyDCRsAsync()
    {
        // Get the logged-in user's ID from the validated JWT.
        // Never accept a creator ID from the frontend.
        var userIdClaim = _httpContextAccessor.HttpContext?
            .User
            .FindFirst(ClaimTypes.NameIdentifier)?
            .Value;

        if (!int.TryParse(userIdClaim, out var currentUserId))
        {
            throw new UnauthorizedAccessException(
                "Unable to identify the logged-in user.");
        }

        // Ensure the authenticated account still exists and is active.
        var isActiveUser = await _context.AppUsers
            .AnyAsync(user =>
                user.Id == currentUserId &&
                user.IsActive);

        if (!isActiveUser)
        {
            throw new UnauthorizedAccessException(
                "The logged-in user is inactive or does not exist.");
        }

        // Retrieve only DCRs raised by this user.
        var requests = await _context.DCRRequests
            .AsNoTracking()
            .Where(request =>
                request.CreatedByUserId == currentUserId)
            .Include(request => request.Department)
            .Include(request => request.DocumentType)
            .Include(request => request.CreatedByUser)
            .OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.Id)
            .ToListAsync();

        if (requests.Count == 0)
        {
            return new List<MyDCRRequestDto>();
        }

        var requestIds = requests
            .Select(request => request.Id)
            .ToList();

        // Retrieve workflow instances for these requests.
        var workflows = await _context.WorkFlowInstances
            .AsNoTracking()
            .Where(workflow => requestIds.Contains(workflow.DCRRequestId))
            .Include(workflow => workflow.DepartmentApprovalMapping)
            .ToListAsync();

        var workflowIds = workflows
            .Select(workflow => workflow.Id)
            .ToList();

        // Retrieve every approval stage, including pending stages.
        var workflowStages = workflowIds.Count == 0
            ? new List<WorkflowStage>()
            : await _context.WorkflowStages
                .AsNoTracking()
                .Where(stage =>
                    workflowIds.Contains(stage.WorkflowInstanceId))
                .Include(stage => stage.Approver)
                .Include(stage => stage.DepartmentApprovalLevel)
                .OrderBy(stage => stage.StageOrder)
                .ToListAsync();

        // Retrieve all recorded actions for these workflow instances.
        var actions = workflowIds.Count == 0
            ? new List<WorkflowAction>()
            : await _context.WorkflowActions
                .AsNoTracking()
                .Where(action =>
                    action.WorkflowStage != null &&
                    workflowIds.Contains(
                        action.WorkflowStage.WorkflowInstanceId))
                .Include(action => action.WorkflowStage)
                .OrderBy(action => action.ActionAt)
                .ToListAsync();

        // Keep the latest recorded action for each stage.
        var latestActionByStage = actions
            .GroupBy(action => action.WorkflowStageId)
            .ToDictionary(
                group => group.Key,
                group => group.Last());

        // Organize workflows by DCR request.
        var workflowByRequestId = workflows
            .GroupBy(workflow => workflow.DCRRequestId)
            .ToDictionary(
                group => group.Key,
                group => group.First());

        // Organize stages by workflow instance.
        var stagesByWorkflowId = workflowStages
            .GroupBy(stage => stage.WorkflowInstanceId)
            .ToDictionary(
                group => group.Key,
                group => group.ToList());

        var result = new List<MyDCRRequestDto>(
            requests.Count);

        foreach (var request in requests)
        {
            workflowByRequestId.TryGetValue(
                request.Id,
                out var workflow);

            var stages = workflow != null &&
                stagesByWorkflowId.TryGetValue(
                    workflow.Id,
                    out var workflowStageList)
                    ? workflowStageList
                    : new List<WorkflowStage>();

            // Identify the stage currently awaiting approval.
            var currentStage = stages.FirstOrDefault(stage =>
                string.Equals(
                    stage.Status,
                    "InProgress",
                    StringComparison.OrdinalIgnoreCase));

            // Convert every workflow stage into a response DTO.
            var stageDtos = stages.Select(stage =>
            {
                latestActionByStage.TryGetValue(
                    stage.Id,
                    out var latestAction);

                return new DCRRequestApprovalStageDto
                {
                    StageOrder = stage.StageOrder,

                    ApprovalType =
                        stage.DepartmentApprovalLevel?.ApprovalType
                        ?? string.Empty,

                    ApproverName =
                        stage.Approver?.FullName
                        ?? string.Empty,

                    Status = stage.Status,

                    ActionAt =
                        latestAction?.ActionAt
                        ?? stage.ActionTakenAt,

                    Action = latestAction?.Action,

                    Comments = latestAction?.Comments
                };
            }).ToList();

            result.Add(new MyDCRRequestDto
            {
                DCRRequestId = request.Id,

                ReferenceNumber = request.ReferenceNumber,

                RequestDate = request.RequestDate,

                RequestType = request.RequestType,

                Standard = request.Standard,

                DocumentTypeName =
                    request.DocumentType?.TypeName
                    ?? string.Empty,

                DocumentNo = request.DocumentNo,

                DocumentTitle = request.DocumentTitle,

                DepartmentName =
                    request.Department?.DepartmentName
                    ?? string.Empty,

                CreatorName = request.CreatedByUser?.FullName,

                RejectionReason = request.RejectionReason,

                ApprovalMatrixVersion = workflow?.DepartmentApprovalMapping?.ConfigVersion,

                CurrentApproverName = currentStage?.Approver?.FullName,

                CurrentRevisionNumber = request.CurrentRevisionNumber,

                NewRevisionNumber = request.NewRevisionNumber,

                ProcessOwnerName = request.ProcessOwnerName,

                DescriptionBeforechange = request.DescriptionBeforechange,

                DescriptionAfterchange = request.DescriptionAfterchange,

                Reasonforchange = request.Reasonforchange,

                EffectiveDateofImplementation = request.EffectiveDateofImplementation,

                ApprovalDate = request.ApprovalDate,

                OverallStatus = request.Status,

                CurrentStageOrder = currentStage?.StageOrder,

                CurrentApprovalType =
                    currentStage?.DepartmentApprovalLevel?.ApprovalType,

                TotalApprovalLevels = stages.Count,

                CompletedApprovalLevels = stages.Count(stage =>
                    string.Equals(
                        stage.Status,
                        "Approved",
                        StringComparison.OrdinalIgnoreCase)),

                CreatedAt = request.CreatedAt,

                ApprovalStages = stageDtos
            });
        }

        return result;
    }
}