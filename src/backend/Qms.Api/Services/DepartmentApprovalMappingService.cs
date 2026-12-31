
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs.DepartmentApprovalMappings;
using Qms.Api.Models;
using Qms.Api.Services.Interfaces;

namespace Qms.Api.Services.Implementations;

public class DepartmentApprovalMappingService
    : IDepartmentApprovalMappingService
{
    private readonly QmsDbContext _context;

    public DepartmentApprovalMappingService(QmsDbContext context)
    {
        _context = context;
    }

    // GET ALL CONFIGURATIONS
    public async Task<List<DepartmentApprovalMappingDto>> GetAllAsync()
    {
        // The admin screen shows only the latest configuration for each department.
        // Older versions remain stored for audit/history and are not deleted.
        var mappings = await GetMappingQuery()
            .OrderBy(x => x.DepartmentId)
            .ThenByDescending(x => x.ConfigVersion)
            .ToListAsync();

        return mappings
            .GroupBy(x => x.DepartmentId)
            .Select(group => group.OrderByDescending(x => x.ConfigVersion).First())
            .OrderBy(x => x.QMSDepartment?.DepartmentName)
            .Select(MapToDto)
            .ToList();
    }

    // GET CONFIGURATION BY ID
    public async Task<DepartmentApprovalMappingDto?> GetByIdAsync(int id)
    {
        var mapping = await GetMappingQuery()
            .FirstOrDefaultAsync(x => x.Id == id);

        return mapping == null ? null : MapToDto(mapping);
    }

    // GET ACTIVE EMPLOYEES FOR DCR CREATOR SELECTION
    // Only employees belonging to the selected department.
    public async Task<List<ApprovalMappingEmployeeDto>>
        GetCreatorEmployeesAsync(int departmentId)
    {
        var departmentExists = await _context.QMSDepartments
            .AnyAsync(x =>
                x.DepartmentId == departmentId && x.IsActive);

        if (!departmentExists)
        {
            throw new InvalidOperationException(
                "Department not found or inactive.");
        }

        return await _context.AppUsers
            .Where(x =>
                x.IsActive &&
                x.DepartmentId == departmentId)
            .OrderBy(x => x.FullName)
            .Select(x => new ApprovalMappingEmployeeDto
            {
                EmployeeId = x.EmployeeId,
                FullName = x.FullName,
                Role = x.Role,
                DepartmentId = x.DepartmentId
            })
            .ToListAsync();
    }

    // GET ALL ACTIVE EMPLOYEES FOR APPROVER SELECTION
    // No department or role restriction.
    public async Task<List<ApprovalMappingEmployeeDto>>
        GetApproverEmployeesAsync()
    {
        return await _context.AppUsers
            .Where(x => x.IsActive)
            .OrderBy(x => x.FullName)
            .Select(x => new ApprovalMappingEmployeeDto
            {
                EmployeeId = x.EmployeeId,
                FullName = x.FullName,
                Role = x.Role,
                DepartmentId = x.DepartmentId
            })
            .ToListAsync();
    }

    // CREATE NEW WORKFLOW CONFIGURATION
    public async Task<(bool Success, string Message, int? MappingId,
        int? ConfigVersion)> CreateAsync(
        CreateDepartmentApprovalMappingDto dto,
        string createdByEmployeeId)
    {
        if (string.IsNullOrWhiteSpace(createdByEmployeeId))
        {
            return (false,
                "Logged-in Employee ID is missing.", null, null);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        try
        {
            // Only an active QMS Admin can create configurations.
            var isAdmin = await IsActiveQmsAdminAsync(
                createdByEmployeeId);

            if (!isAdmin)
            {
                return (false,
                    "Only an active QMS Admin can create workflow configurations.",
                    null, null);
            }

            var department = await _context.QMSDepartments
                .FirstOrDefaultAsync(x =>
                    x.DepartmentId == dto.DepartmentId &&
                    x.IsActive);

            if (department == null)
            {
                return (false,
                    "Invalid or inactive department.", null, null);
            }

            // A department receives version 1 only once. Existing departments
            // must use Edit (new version) or Activate (same version).
            var mappingExists = await _context.DepartmentApprovalMappings
                .AnyAsync(x => x.DepartmentId == dto.DepartmentId);

            if (mappingExists)
            {
                return (false,
                    "An approval mapping already exists for this department. Use Edit or Activate on its current mapping.",
                    null, null);
            }

            // Validate creators and approval levels.
            var validationMessage = await ValidateConfigurationAsync(
                dto.DepartmentId,
                dto.CreatorEmployeeIds,
                dto.ApprovalLevels);

            if (validationMessage != null)
            {
                return (false, validationMessage, null, null);
            }

            // Get latest configuration version.
            var latestVersion =
                await _context.DepartmentApprovalMappings
                    .Where(x => x.DepartmentId == dto.DepartmentId)
                    .Select(x => (int?)x.ConfigVersion)
                    .MaxAsync() ?? 0;

            var now = DateTime.UtcNow;

            // Create parent mapping.
            var mapping = new DepartmentApprovalMapping
            {
                DepartmentId = dto.DepartmentId,
                ConfigVersion = latestVersion + 1,
                IsActive = true,
                CreatedByEmployeeId = createdByEmployeeId,
                CreatedAtUtc = now
            };

            // Create DCR creator records.
            mapping.DCRCreators = dto.CreatorEmployeeIds
                .Distinct()
                .Select(employeeId => new DepartmentDCRCreator
                {
                    CreatorEmployeeId = employeeId,
                    CreatedAtUtc = now
                })
                .ToList();

            // Create approval levels in configured order.
            mapping.ApprovalLevels = (dto.ApprovalLevels ?? new List<CreateApprovalLevelDto>())
                .OrderBy(x => x.LevelNumber)
                .Select(level => new DepartmentApprovalLevel
                {
                    LevelNumber = level.LevelNumber,
                    ApprovalType = level.ApprovalType,
                    ApproverEmployeeId = level.ApproverEmployeeId,
                    IsActive = level.IsActive,
                    CreatedAtUtc = now
                })
                .ToList();

            _context.DepartmentApprovalMappings.Add(mapping);

            // Save mapping and child records together.
            await _context.SaveChangesAsync();

            // Commit only after every record is saved successfully.
            await transaction.CommitAsync();

            return (true,
                "Department approval mapping created successfully.",
                mapping.Id,
                mapping.ConfigVersion);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // EDIT THE CURRENT CONFIGURATION BY CREATING A NEW VERSION.
    // The new version retains the current active/inactive status.
    public async Task<(bool Success, string Message)> UpdateAsync(
        int id,
        UpdateDepartmentApprovalMappingDto dto,
        string createdByEmployeeId)
    {
        if (string.IsNullOrWhiteSpace(createdByEmployeeId))
            return (false, "Logged-in Employee ID is missing.");

        await using var transaction = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            if (!await IsActiveQmsAdminAsync(createdByEmployeeId))
                return (false, "Only an active QMS Admin can update workflow configurations.");

            var mapping = await _context.DepartmentApprovalMappings
                .Include(x => x.DCRCreators)
                .Include(x => x.ApprovalLevels)
                .Include(x => x.QMSDepartment)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (mapping == null)
                return (false, "Department approval mapping not found.");

            if (mapping.QMSDepartment == null || !mapping.QMSDepartment.IsActive)
                return (false, "This department is inactive. Activate the department before editing its mapping.");

            var validationMessage = await ValidateConfigurationAsync(
                mapping.DepartmentId,
                dto.CreatorEmployeeIds,
                dto.ApprovalLevels ?? new List<CreateApprovalLevelDto>());

            if (validationMessage != null)
                return (false, validationMessage);

            var latestVersion = await _context.DepartmentApprovalMappings
                .Where(x => x.DepartmentId == mapping.DepartmentId)
                .Select(x => (int?)x.ConfigVersion)
                .MaxAsync() ?? mapping.ConfigVersion;

            var now = DateTime.UtcNow;
            var wasActive = mapping.IsActive;

            // Enforce a single active configuration per department, even if older
            // data contains an active historical version from previous behaviour.
            var activeVersions = await _context.DepartmentApprovalMappings
                .Where(x => x.DepartmentId == mapping.DepartmentId && x.IsActive)
                .ToListAsync();
            foreach (var activeVersion in activeVersions)
            {
                activeVersion.IsActive = false;
                activeVersion.UpdatedAtUtc = now;
            }

            var newMapping = new DepartmentApprovalMapping
            {
                DepartmentId = mapping.DepartmentId,
                ConfigVersion = latestVersion + 1,
                IsActive = wasActive,
                CreatedByEmployeeId = createdByEmployeeId,
                CreatedAtUtc = now,
                DCRCreators = dto.CreatorEmployeeIds.Distinct().Select(employeeId => new DepartmentDCRCreator
                {
                    CreatorEmployeeId = employeeId,
                    CreatedAtUtc = now
                }).ToList(),
                ApprovalLevels = (dto.ApprovalLevels ?? new List<CreateApprovalLevelDto>())
                    .OrderBy(level => level.LevelNumber)
                    .Select(level => new DepartmentApprovalLevel
                    {
                        LevelNumber = level.LevelNumber,
                        ApprovalType = level.ApprovalType,
                        ApproverEmployeeId = level.ApproverEmployeeId,
                        RedirectedApproverEmployeeId = level.RedirectedApproverEmployeeId,
                        IsActive = level.IsActive,
                        CreatedAtUtc = now
                    }).ToList()
            };

            _context.DepartmentApprovalMappings.Add(newMapping);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Department approval mapping updated to version {newMapping.ConfigVersion}.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Activate/deactivate the exact selected version. Status changes never create versions.
    public async Task<(bool Success, string Message)> SetStatusAsync(
        int id, bool isActive, string createdByEmployeeId)
    {
        if (string.IsNullOrWhiteSpace(createdByEmployeeId))
            return (false, "Logged-in Employee ID is missing.");

        await using var transaction = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            if (!await IsActiveQmsAdminAsync(createdByEmployeeId))
                return (false, "Only an active QMS Admin can change workflow status.");

            var mapping = await _context.DepartmentApprovalMappings
                .Include(x => x.QMSDepartment)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (mapping == null)
                return (false, "Department approval mapping not found.");

            if (isActive && (mapping.QMSDepartment == null || !mapping.QMSDepartment.IsActive))
                return (false, "An inactive department's approval mapping cannot be activated.");

            if (mapping.IsActive == isActive)
                return (true, $"Department approval mapping is already {(isActive ? "active" : "inactive")}.");

            if (isActive)
            {
                var otherActiveMappings = await _context.DepartmentApprovalMappings
                    .Where(x => x.DepartmentId == mapping.DepartmentId && x.IsActive && x.Id != mapping.Id)
                    .ToListAsync();

                foreach (var other in otherActiveMappings)
                {
                    other.IsActive = false;
                    other.UpdatedAtUtc = DateTime.UtcNow;
                }
            }

            mapping.IsActive = isActive;
            mapping.UpdatedAtUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, isActive
                ? $"Version {mapping.ConfigVersion} activated successfully."
                : $"Version {mapping.ConfigVersion} deactivated successfully.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // DEACTIVATE CONFIGURATION INSTEAD OF PHYSICALLY DELETING IT
    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var mapping = await _context.DepartmentApprovalMappings
            .FirstOrDefaultAsync(x => x.Id == id);

        if (mapping == null)
        {
            return (false,
                "Department approval mapping not found.");
        }

        if (!mapping.IsActive)
        {
            return (true,
                "Department approval mapping is already inactive.");
        }

        mapping.IsActive = false;
        mapping.UpdatedAtUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return (true,
            "Department approval mapping deactivated successfully.");
    }

    // CHECK WHETHER EMPLOYEE IS AN ACTIVE QMS ADMIN
    private async Task<bool> IsActiveQmsAdminAsync(
        string employeeId)
    {
        return await _context.AppUsers
            .AnyAsync(x =>
                x.EmployeeId == employeeId &&
                x.IsActive &&
                x.Role == QmsRole.QmsAdmin);
    }

    // COMMON QUERY FOR LOADING CONFIGURATION DETAILS
    private IQueryable<DepartmentApprovalMapping> GetMappingQuery()
    {
        return _context.DepartmentApprovalMappings
            .Include(x => x.QMSDepartment)
            .Include(x => x.CreatedByEmployee)
            .Include(x => x.DCRCreators)
                .ThenInclude(x => x.CreatorEmployee)
            .Include(x => x.ApprovalLevels)
                .ThenInclude(x => x.ApproverEmployee);
    }

    // VALIDATE WORKFLOW CONFIGURATION
    private async Task<string?> ValidateConfigurationAsync(
        int departmentId,
        List<string> creatorEmployeeIds,
        List<CreateApprovalLevelDto> approvalLevels)
    {
        if (creatorEmployeeIds == null ||
            creatorEmployeeIds.Count == 0)
        {
            return "At least one DCR creator must be selected.";
        }

        approvalLevels ??= new List<CreateApprovalLevelDto>();

        if (creatorEmployeeIds.Any(string.IsNullOrWhiteSpace))
        {
            return "Creator Employee IDs cannot be empty.";
        }

        if (creatorEmployeeIds.Distinct().Count() !=
            creatorEmployeeIds.Count)
        {
            return "Duplicate creator Employee IDs are not allowed.";
        }

        // Validate DCR creators.
        // Any role is allowed, but employees must be active
        // and belong to the selected department.
        var creators = await _context.AppUsers
            .Where(x =>
                creatorEmployeeIds.Contains(x.EmployeeId) &&
                x.IsActive)
            .ToListAsync();

        if (creators.Count != creatorEmployeeIds.Count)
        {
            return "One or more selected creators are invalid or inactive.";
        }

        if (creators.Any(x => x.DepartmentId != departmentId))
        {
            return "All creators must belong to the selected department.";
        }

        // Validate approval levels.
        if (approvalLevels.Any(x => x.LevelNumber < 1))
        {
            return "LevelNumber must be greater than zero.";
        }

        if (approvalLevels.Select(x => x.LevelNumber).Distinct().Count()
            != approvalLevels.Count)
        {
            return "Duplicate approval level numbers are not allowed.";
        }

        var validTypes = new[] { "Department", "QMSFinal" };

        if (approvalLevels.Count(x => x.ApprovalType == "QMSFinal") != 1)
        {
            return "Exactly one QMS Final approver must be configured. Department approval levels are optional.";
        }

        if (approvalLevels.Any(x =>
            string.IsNullOrWhiteSpace(x.ApprovalType) ||
            !validTypes.Contains(x.ApprovalType)))
        {
            return "ApprovalType must be Department or QMSFinal.";
        }

        if (approvalLevels.Any(x =>
            string.IsNullOrWhiteSpace(x.ApproverEmployeeId)))
        {
            return "Approver Employee ID is required for every level.";
        }

        var approverIds = approvalLevels
            .Select(x => x.ApproverEmployeeId)
            .Distinct()
            .ToList();

        // Any active employee can be an approver.
        // No role or department restriction is applied.
        var approvers = await _context.AppUsers
            .Where(x =>
                approverIds.Contains(x.EmployeeId) &&
                x.IsActive)
            .ToListAsync();

        if (approvers.Count != approverIds.Count)
        {
            return "One or more approvers are invalid or inactive.";
        }

        // QMSFinal is reserved for an active QMS Admin and must be the
        // final stage in every department's approval matrix.
        var finalLevel = approvalLevels.Single(x => x.ApprovalType == "QMSFinal");
        if (finalLevel.LevelNumber != approvalLevels.Max(x => x.LevelNumber))
        {
            return "QMS Admin final approval must be the last approval level.";
        }

        var finalApprover = approvers.FirstOrDefault(x =>
            x.EmployeeId == finalLevel.ApproverEmployeeId);
        if (finalApprover == null ||
            !string.Equals(finalApprover.Role, QmsRole.QmsAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return "The QMSFinal approver must be an active user with the QMS Admin role.";
        }

        return null;
    }

    // MAP ENTITY TO DTO
    private static DepartmentApprovalMappingDto MapToDto(
        DepartmentApprovalMapping mapping)
    {
        return new DepartmentApprovalMappingDto
        {
            Id = mapping.Id,
            DepartmentId = mapping.DepartmentId,
            DepartmentName =
                mapping.QMSDepartment?.DepartmentName ?? "",

            ConfigVersion = mapping.ConfigVersion,
            IsActive = mapping.IsActive,

            CreatedByEmployeeId = mapping.CreatedByEmployeeId,
            CreatedByEmployeeName =
                mapping.CreatedByEmployee?.FullName ?? "",

            CreatedAtUtc = mapping.CreatedAtUtc,
            UpdatedAtUtc = mapping.UpdatedAtUtc,

            DCRCreators = mapping.DCRCreators
                .Select(x => new DCRCreatorDto
                {
                    CreatorEmployeeId = x.CreatorEmployeeId,
                    CreatorEmployeeName =
                        x.CreatorEmployee?.FullName ?? ""
                })
                .ToList(),

            ApprovalLevels = mapping.ApprovalLevels
                .OrderBy(x => x.LevelNumber)
                .Select(x => new ApprovalLevelDto
                {
                    Id = x.Id,
                    LevelNumber = x.LevelNumber,
                    ApprovalType = x.ApprovalType,

                    ApproverEmployeeId = x.ApproverEmployeeId,
                    ApproverEmployeeName =
                        x.ApproverEmployee?.FullName ?? "",

                    IsActive = x.IsActive
                })
                .ToList()
        };
    }
}
