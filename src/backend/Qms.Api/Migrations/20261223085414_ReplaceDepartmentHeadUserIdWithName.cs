using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qms.Api.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceDepartmentHeadUserIdWithName : Migration
    {
        /// <inheritdoc />
       
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.Sql(@"
        IF COL_LENGTH('dbo.QMSDepartments', 'DepartmentHeadUserId') IS NOT NULL
        BEGIN
            IF EXISTS (
                SELECT 1 FROM sys.foreign_keys
                WHERE name = 'FK_QMSDepartments_AppUsers_DepartmentHeadUserId'
            )
                ALTER TABLE dbo.QMSDepartments
                DROP CONSTRAINT FK_QMSDepartments_AppUsers_DepartmentHeadUserId;

            IF EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = 'IX_QMSDepartments_DepartmentHeadUserId'
                AND object_id = OBJECT_ID('dbo.QMSDepartments')
            )
                DROP INDEX IX_QMSDepartments_DepartmentHeadUserId
                ON dbo.QMSDepartments;

            ALTER TABLE dbo.QMSDepartments
            DROP COLUMN DepartmentHeadUserId;
        END;

        IF COL_LENGTH('dbo.QMSDepartments', 'DepartmentHeadName') IS NULL
        BEGIN
            ALTER TABLE dbo.QMSDepartments
            ADD DepartmentHeadName nvarchar(150) NULL;
        END;
    ");
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.Sql(@"
        IF COL_LENGTH('dbo.QMSDepartments', 'DepartmentHeadName') IS NOT NULL
            ALTER TABLE dbo.QMSDepartments
            DROP COLUMN DepartmentHeadName;

        IF COL_LENGTH('dbo.QMSDepartments', 'DepartmentHeadUserId') IS NULL
        BEGIN
            ALTER TABLE dbo.QMSDepartments
            ADD DepartmentHeadUserId int NULL;
        END;

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE name = 'IX_QMSDepartments_DepartmentHeadUserId'
            AND object_id = OBJECT_ID('dbo.QMSDepartments')
        )
            CREATE INDEX IX_QMSDepartments_DepartmentHeadUserId
            ON dbo.QMSDepartments(DepartmentHeadUserId);

        IF NOT EXISTS (
            SELECT 1 FROM sys.foreign_keys
            WHERE name = 'FK_QMSDepartments_AppUsers_DepartmentHeadUserId'
        )
            ALTER TABLE dbo.QMSDepartments
            ADD CONSTRAINT FK_QMSDepartments_AppUsers_DepartmentHeadUserId
            FOREIGN KEY (DepartmentHeadUserId)
            REFERENCES dbo.AppUsers(Id)
            ON DELETE NO ACTION;
    ");
}

    }
}
