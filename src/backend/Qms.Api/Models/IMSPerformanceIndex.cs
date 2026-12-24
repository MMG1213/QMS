
namespace Qms.Api.Models;

public class IMSPerformanceIndex
{
    public int Id { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public string? Standard { get; set; }

    public string MeasurementTitle { get; set; } = string.Empty;

    public string? IMSPerformanceIndexFormula { get; set; }

    public string? Targets { get; set; }

    public string? Responsibility { get; set; }

    public string? DepartmentReview { get; set; }

    public string? QPIReview { get; set; }

    public int DocumentTypeId { get; set; }
}
