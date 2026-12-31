
namespace Qms.Api.Models;

public class QMSDepartment
{
    public int DepartmentId { get; set; }

    public string DepartmentCode { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string? DepartmentHeadName { get; set; }

    // Foreign key to AppUsers.Id
    public int? DepartmentHeadUserId { get; set; }

    // Configured Department Head
    public AppUser? DepartmentHeadUser { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<Document> Documents { get; set; }
        = new List<Document>();
}
