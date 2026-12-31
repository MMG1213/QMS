namespace Qms.Api.DTOs;

public class MyDCRRequestDto
{
    public int DCRRequestId { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public DateOnly RequestDate { get; set; }

    public string RequestType { get; set; } = string.Empty;

    public string Standard { get; set; } = string.Empty;

    public string DocumentTypeName { get; set; } = string.Empty;

    public string? DocumentNo { get; set; }

    public string? DocumentTitle { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public string? CreatorName { get; set; }

    public string? RejectionReason { get; set; }

    public int? ApprovalMatrixVersion { get; set; }

    public string? CurrentApproverName { get; set; }

    public int? CurrentRevisionNumber { get; set; }

    public int? NewRevisionNumber { get; set; }

    public string? ProcessOwnerName { get; set; }

    public string? DescriptionBeforechange { get; set; }

    public string? DescriptionAfterchange { get; set; }

    public string? Reasonforchange { get; set; }

    public DateOnly? EffectiveDateofImplementation { get; set; }

    public DateOnly? ApprovalDate { get; set; }

    public string OverallStatus { get; set; } = string.Empty;

    public int? CurrentStageOrder { get; set; }

    public string? CurrentApprovalType { get; set; }

    public int TotalApprovalLevels { get; set; }

    public int CompletedApprovalLevels { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<DCRRequestApprovalStageDto> ApprovalStages { get; set; }
        = new();
}

public class DCRRequestApprovalStageDto
{
    public int StageOrder { get; set; }

    public string ApprovalType { get; set; } = string.Empty;

    public string ApproverName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime? ActionAt { get; set; }

    public string? Action { get; set; }

    public string? Comments { get; set; }
}