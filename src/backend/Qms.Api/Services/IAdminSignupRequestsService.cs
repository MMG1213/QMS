
using Qms.Api.DTOs;

namespace Qms.Api.Services;

public interface IAdminSignupRequestService
{
    Task<List<AdminSignupRequestDto>> GetRequestsAsync(
        string status);

    Task<AdminSignupReviewResult> ReviewAsync(
        int id,
        string decision,
        int reviewerId);
}

public class ExistingDepartmentHeadInfo
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
}

public class AdminSignupReviewResult
{
    public bool Succeeded { get; private set; }
    public int StatusCode { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public string? Code { get; private set; }
    public string? DepartmentName { get; private set; }
    public ExistingDepartmentHeadInfo? ExistingDepartmentHead { get; private set; }
    public int RequestId { get; private set; }
    public string Status { get; private set; } = string.Empty;

    public static AdminSignupReviewResult Success(
        int requestId,
        string status,
        string message)
    {
        return new AdminSignupReviewResult
        {
            Succeeded = true,
            StatusCode = 200,
            RequestId = requestId,
            Status = status,
            Message = message
        };
    }

    public static AdminSignupReviewResult Failure(
        int statusCode,
        string message)
    {
        return new AdminSignupReviewResult
        {
            Succeeded = false,
            StatusCode = statusCode,
            Message = message
        };
    }

    public static AdminSignupReviewResult DepartmentHeadConflict(
        string? departmentName,
        ExistingDepartmentHeadInfo existingHead)
    {
        return new AdminSignupReviewResult
        {
            Succeeded = false,
            StatusCode = 409,
            Code = "ACTIVE_DEPARTMENT_HEAD_EXISTS",
            Message = "An active Department Head already exists for this department. Deactivate the existing Department Head through Manage User Access before approving this signup request.",
            DepartmentName = departmentName,
            ExistingDepartmentHead = existingHead
        };
    }
}
