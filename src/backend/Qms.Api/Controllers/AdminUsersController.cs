
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qms.Api.Data;
using Qms.Api.DTOs;
using Qms.Api.Models;

namespace Qms.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = QmsRole.QmsAdmin)]
public class AdminUsersController : ControllerBase
{
    private readonly QmsDbContext _context;
    private readonly IPasswordHasher<AppUser> _passwordHasher;

    public AdminUsersController(
        QmsDbContext context,
        IPasswordHasher<AppUser> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // GET: api/admin/users
    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _context.AppUsers
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                u.Id,
                u.EmployeeId,
                u.FullName,
                u.Email,
                u.DepartmentId,
                DepartmentName = u.QMSDepartment == null
                    ? null
                    : u.QMSDepartment.DepartmentName,
                u.Role,
                u.IsActive,
                u.CreatedAtUtc
            })
            .ToListAsync();

        return Ok(users);
    }

    // GET: api/admin/users/departments
    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments()
    {
        var departments = await _context.QMSDepartments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.DepartmentName)
            .Select(d => new
            {
                id = d.DepartmentId,
                deptName = d.DepartmentName
            })
            .ToListAsync();

        return Ok(departments);
    }

    // POST: api/admin/users
    [HttpPost]
    public async Task<IActionResult> CreateUser(
        [FromBody] AdminCreateUserRequest request)
    {
        var employeeId = request.EmployeeId?.Trim() ?? string.Empty;
        var fullName = request.FullName?.Trim() ?? string.Empty;
        var email = request.Email?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(employeeId) ||
            string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "All required fields must be provided."
            });
        }

        var allowedRoles = new[]
        {
            QmsRole.User,
            QmsRole.DepartmentHead
        };

        if (!allowedRoles.Contains(request.Role, StringComparer.Ordinal))
        {
            return BadRequest(new { message = "Invalid role." });
        }

        if (!request.DepartmentId.HasValue)
        {
            return BadRequest(new
            {
                message = "A department is required for this role."
            });
        }

        var department = await _context.QMSDepartments
            .FirstOrDefaultAsync(d =>
                d.DepartmentId == request.DepartmentId.Value &&
                d.IsActive);

        if (department == null)
        {
            return BadRequest(new
            {
                message = "The selected department is invalid or inactive."
            });
        }

        // Enforce one active Department Head per department.
        if (request.Role == QmsRole.DepartmentHead)
        {
            var existingHead = await _context.AppUsers
                .AsNoTracking()
                .Where(u =>
                    u.Role == QmsRole.DepartmentHead &&
                    u.IsActive &&
                    u.DepartmentId == request.DepartmentId.Value)
                .Select(u => new
                {
                    u.EmployeeId,
                    u.FullName,
                    u.Email
                })
                .FirstOrDefaultAsync();

            if (existingHead != null)
            {
                return Conflict(new
                {
                    code = "ACTIVE_DEPARTMENT_HEAD_EXISTS",
                    message =
                        $"An active Department Head already exists for {department.DepartmentName}. " +
                        "Deactivate the existing Department Head account before creating another one.",
                    existingDepartmentHead = existingHead,
                    departmentName = department.DepartmentName
                });
            }
        }

        var employeeExists = await _context.AppUsers
            .AnyAsync(u => u.EmployeeId == employeeId);

        if (employeeExists)
        {
            return Conflict(new
            {
                message = "Employee ID is already registered."
            });
        }

        var emailExists = await _context.AppUsers
            .AnyAsync(u => u.Email == email);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "Email is already registered."
            });
        }

        var user = new AppUser
        {
            EmployeeId = employeeId,
            FullName = fullName,
            Email = email,
            DepartmentId = request.DepartmentId,
            Role = request.Role,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        _context.AppUsers.Add(user);

        try
        {
            if (user.Role == QmsRole.DepartmentHead)
            {
                department!.DepartmentHeadUser = user;
                department.UpdatedAtUtc = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _context.Entry(user).State = EntityState.Detached;

            // Recheck whether another request created a Department Head
            // between our initial check and SaveChangesAsync.
            if (request.Role == QmsRole.DepartmentHead)
            {
                var existingHead = await _context.AppUsers
                    .AsNoTracking()
                    .Where(u =>
                        u.Role == QmsRole.DepartmentHead &&
                        u.IsActive &&
                        u.DepartmentId == request.DepartmentId.Value)
                    .Select(u => new
                    {
                        u.EmployeeId,
                        u.FullName,
                        u.Email
                    })
                    .FirstOrDefaultAsync();

                if (existingHead != null)
                {
                    return Conflict(new
                    {
                        code = "ACTIVE_DEPARTMENT_HEAD_EXISTS",
                        message =
                            "An active Department Head already exists for this department. " +
                            "Deactivate the existing account before creating another one.",
                        existingDepartmentHead = existingHead,
                        departmentName = department.DepartmentName
                    });
                }
            }

            return Conflict(new
            {
                message =
                    "Employee ID or email is already registered, or the account could not be created because of a database constraint."
            });
        }

        return Created(
            $"/api/admin/users/{user.Id}",
            new
            {
                user.Id,
                user.EmployeeId,
                user.FullName,
                user.Email,
                user.DepartmentId,
                user.Role,
                user.IsActive
            });
    }

    // PATCH: api/admin/users/{id}/status
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] AdminUpdateUserStatusRequest request)
    {
        var user = await _context.AppUsers
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "Account not found."
            });
        }

        var currentAdminId = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (user.Role == QmsRole.QmsAdmin &&
            user.IsActive &&
            !request.IsActive &&
            currentAdminId == user.Id.ToString())
        {
            return BadRequest(new
            {
                message = "You cannot deactivate your own account."
            });
        }

        if (user.Role == QmsRole.QmsAdmin &&
            user.IsActive &&
            !request.IsActive)
        {
            var otherActiveAdmins = await _context.AppUsers
                .CountAsync(u =>
                    u.Role == QmsRole.QmsAdmin &&
                    u.IsActive &&
                    u.Id != user.Id);

            if (otherActiveAdmins == 0)
            {
                return BadRequest(new
                {
                    message =
                        "The last active QMS Admin cannot be deactivated."
                });
            }
        }

        // Prevent activation when another active Department Head
        // already exists in the same department.
        if (!user.IsActive &&
            request.IsActive &&
            user.Role == QmsRole.DepartmentHead &&
            user.DepartmentId.HasValue)
        {
            var existingHead = await _context.AppUsers
                .AsNoTracking()
                .Where(u =>
                    u.Id != user.Id &&
                    u.Role == QmsRole.DepartmentHead &&
                    u.IsActive &&
                    u.DepartmentId == user.DepartmentId)
                .Select(u => new
                {
                    u.EmployeeId,
                    u.FullName,
                    u.Email
                })
                .FirstOrDefaultAsync();

            if (existingHead != null)
            {
                var departmentName = await _context.QMSDepartments
                    .Where(d => d.DepartmentId == user.DepartmentId.Value)
                    .Select(d => d.DepartmentName)
                    .FirstOrDefaultAsync();

                return Conflict(new
                {
                    code = "ACTIVE_DEPARTMENT_HEAD_EXISTS",
                    message =
                        "Another active Department Head already exists. " +
                        "Deactivate that account before activating this one.",
                    existingDepartmentHead = existingHead,
                    departmentName
                });
            }
        }

        var statusChanged = user.IsActive != request.IsActive;

        if (statusChanged)
        {
            // Revoke all previously issued JWTs when account status changes.
            user.TokenVersion++;
        }

        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = DateTime.UtcNow;

        if (user.Role == QmsRole.DepartmentHead && user.DepartmentId.HasValue)
        {
            var department = await _context.QMSDepartments
                .FirstOrDefaultAsync(d => d.DepartmentId == user.DepartmentId.Value);

            if (department != null)
            {
                if (!request.IsActive && department.DepartmentHeadUserId == user.Id)
                {
                    department.DepartmentHeadUserId = null;
                    department.DepartmentHeadUser = null;
                }
                else if (request.IsActive && department.IsActive)
                {
                    department.DepartmentHeadUserId = user.Id;
                    department.DepartmentHeadUser = user;
                }

                department.UpdatedAtUtc = DateTime.UtcNow;
            }
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (request.IsActive &&
                user.Role == QmsRole.DepartmentHead &&
                user.DepartmentId.HasValue)
            {
                var existingHead = await _context.AppUsers
                    .AsNoTracking()
                    .Where(u =>
                        u.Id != user.Id &&
                        u.Role == QmsRole.DepartmentHead &&
                        u.IsActive &&
                        u.DepartmentId == user.DepartmentId)
                    .Select(u => new
                    {
                        u.EmployeeId,
                        u.FullName,
                        u.Email
                    })
                    .FirstOrDefaultAsync();

                if (existingHead != null)
                {
                    user.IsActive = false;
                    _context.Entry(user).State = EntityState.Unchanged;

                    return Conflict(new
                    {
                        code = "ACTIVE_DEPARTMENT_HEAD_EXISTS",
                        message =
                            "Another active Department Head already exists. " +
                            "Deactivate that account before activating this one.",
                        existingDepartmentHead = existingHead
                    });
                }
            }

            throw;
        }

        return Ok(new
        {
            message = request.IsActive
                ? "Account activated."
                : "Account deactivated.",
            user.Id,
            user.IsActive
        });
    }
}
