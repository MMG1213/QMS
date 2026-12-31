
namespace Qms.Api.DTOs;

public class BulkDCRApprovalDto
{
    public List<BulkDCRApprovalItemDto> Requests { get; set; } = new();
}

public class BulkDCRApprovalItemDto
{
    public int DcrRequestId { get; set; }

    // Required for QMS Final approval.
    // Not required for other approval stages.
    public DateOnly? EffectiveDateofImplementation { get; set; }

    public DateOnly? ApprovalDate{ get; set; }
}

public class BulkDCRApprovalResultDto
{
    public int DcrRequestId { get; set; }

    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;
}
