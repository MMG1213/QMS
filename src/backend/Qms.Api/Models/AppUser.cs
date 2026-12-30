
namespace Qms.Api.Models;

public class AppUser
{
    public int Id { get; set; }

    public string EmployeeId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int? DepartmentId { get; set; }

    // AppUsers now references dbo.QMSDepartments.
    public QMSDepartment? QMSDepartment { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = QmsRole.User;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public int TokenVersion { get; set; } = 0;

    public MyProfile? MyProfile { get; set; }
}
