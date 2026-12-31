using System.ComponentModel.DataAnnotations;

namespace Qms.Api.DTOs;

public class UpdateDepartmentRequest
{
    [Required, StringLength(20)]
    public string DepartmentCode { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string DepartmentName { get; set; } = string.Empty;

    [StringLength(150)]
    public string? DepartmentHeadName { get; set; }
}
