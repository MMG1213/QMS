namespace Qms.Api.DTOs;

public class DepartmentAdminDto
{
    public int DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? DepartmentHeadName { get; set; }
    public int? DepartmentHeadUserId { get; set; }
    public string? DepartmentHeadEmployeeId { get; set; }
    public bool IsActive { get; set; }
}
