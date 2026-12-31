using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Qms.Api.Data;

#nullable disable

namespace Qms.Api.Migrations;

[DbContext(typeof(QmsDbContext))]
[Migration("20261231120000_BackfillDepartmentHeadUserMappings")]
public sealed class BackfillDepartmentHeadUserMappings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE department
            SET department.DepartmentHeadUserId = head.Id,
                department.UpdatedAtUtc = SYSUTCDATETIME()
            FROM dbo.QMSDepartments AS department
            INNER JOIN (
                SELECT DepartmentId, MIN(Id) AS Id
                FROM dbo.AppUsers
                WHERE Role = N'Department Head' AND IsActive = 1
                      AND DepartmentId IS NOT NULL
                GROUP BY DepartmentId
                HAVING COUNT(*) = 1
            ) AS head ON head.DepartmentId = department.DepartmentId
            WHERE department.DepartmentHeadUserId IS NULL
              AND department.IsActive = 1;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The mapping may have been updated by normal account-management actions.
        // Do not clear live mappings during rollback.
    }
}
