
using Qms.Api.DTOs.DepartmentApprovalMappings;

namespace Qms.Api.Services.Interfaces;

public interface IDepartmentApprovalMappingService
{
    Task<List<DepartmentApprovalMappingDto>> GetAllAsync();

    Task<DepartmentApprovalMappingDto?> GetByIdAsync(int id);

    // Active employees belonging to the selected department.
    Task<List<ApprovalMappingEmployeeDto>> GetCreatorEmployeesAsync(
        int departmentId);

    // All active employees, irrespective of department or role.
    Task<List<ApprovalMappingEmployeeDto>> GetApproverEmployeesAsync();

    Task<(bool Success, string Message, int? MappingId, int? ConfigVersion)>
        CreateAsync(
            CreateDepartmentApprovalMappingDto dto,
            string createdByEmployeeId);

    Task<(bool Success, string Message)> UpdateAsync(
        int id,
        UpdateDepartmentApprovalMappingDto dto,
        string createdByEmployeeId);

    Task<(bool Success, string Message)> SetStatusAsync(
        int id, bool isActive, string createdByEmployeeId);

    Task<(bool Success, string Message)> DeleteAsync(int id);
}
