namespace Qms.Api.DTOs;

public sealed class MyProfileDto
{
    public int UserId { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? DepartmentHeadName { get; set; }
    public bool HasProfilePhoto { get; set; }
    public bool InAppNotifications { get; set; }
    public string Theme { get; set; } = "System";
}

public sealed class UpdateMyProfilePreferencesRequest
{
    public bool InAppNotifications { get; set; }
    public string Theme { get; set; } = "System";
}

public sealed class UpdateMyProfileDetailsRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
