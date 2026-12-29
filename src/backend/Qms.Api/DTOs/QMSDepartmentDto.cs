
namespace Qms.Api.DTOs;

public class QMSDepartmentDto
{
    public int DepartmentId { get; set; }

    public string DepartmentCode { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string? DepartmentHeadName { get; set; }
}
