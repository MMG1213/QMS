using Qms.Api.Models;
using Microsoft.AspNetCore.Http;

namespace Qms.Api.Services;

/// <summary>
/// The previous all-in-one importer used obsolete worksheet and DocumentType mappings.
/// It is intentionally disabled to prevent data being written to the wrong master-list tables.
/// Use the separately validated imports for ML08, ML09, ML10 and ML11 instead.
/// QPI must be imported through its own independent workflow.
/// </summary>
public sealed class MasterListImportService : IMasterListImportService
{
    public Task<MasterListImportResult> ImportAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return Task.FromResult(MasterListImportResult.InvalidInput(new
            {
                message = "Please select an Excel workbook."
            }));
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(MasterListImportResult.InvalidInput(new
            {
                message = "Only .xlsx files are supported."
            }));
        }

        return Task.FromResult(MasterListImportResult.InvalidInput(new
        {
            message = "The legacy combined Master List importer is disabled because its worksheet layout and ML07–ML11 mappings are obsolete. Use the validated individual imports for ML08 (Standards), ML09 (Machines), ML10 (Testing Instruments), and ML11 (IMS Performance Index). QPI must use its own independent import workflow. No database records were changed."
        }));
    }
}
