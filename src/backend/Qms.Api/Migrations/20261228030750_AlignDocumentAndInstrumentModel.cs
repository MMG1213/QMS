using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qms.Api.Migrations
{
    public partial class AlignDocumentAndInstrumentModel : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Support both known database index structures.
            // Your database: composite index using StandardKey.
            // Friend's database: older DocumentNo-only index.

            migrationBuilder.Sql(@"
                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = N'UX_Documents_DocumentNo_Type_Department_Standard'
                      AND object_id = OBJECT_ID(N'dbo.Documents')
                )
                BEGIN
                    DROP INDEX [UX_Documents_DocumentNo_Type_Department_Standard]
                    ON [dbo].[Documents];
                END;

                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = N'IX_Documents_DocumentNo'
                      AND object_id = OBJECT_ID(N'dbo.Documents')
                )
                BEGIN
                    DROP INDEX [IX_Documents_DocumentNo]
                    ON [dbo].[Documents];
                END;

                IF COL_LENGTH(N'dbo.Documents', N'StandardKey') IS NOT NULL
                BEGIN
                    ALTER TABLE [dbo].[Documents]
                    DROP COLUMN [StandardKey];
                END;
            ");

            // Allow nullable instrument fields.
            migrationBuilder.AlterColumn<string>(
                name: "Remarks",
                table: "TestingOrMeasuringInstruments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "InstrumentSlNum",
                table: "TestingOrMeasuringInstruments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "InstrumentRange",
                table: "TestingOrMeasuringInstruments",
                type: "nvarchar(75)",
                maxLength: 75,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(75)",
                oldMaxLength: 75);

            // Change Standard from nvarchar(max) to nvarchar(450).
            migrationBuilder.AlterColumn<string>(
                name: "Standard",
                table: "Documents",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            // Create the new filtered unique index.
            migrationBuilder.CreateIndex(
                name: "IX_Documents_DocumentNo_DocumentTypeId_DepartmentId_Standard",
                table: "Documents",
                columns: new[]
                {
                    "DocumentNo",
                    "DocumentTypeId",
                    "DepartmentId",
                    "Standard"
                },
                unique: true,
                filter: "[Standard] IS NOT NULL");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Documents_DocumentNo_DocumentTypeId_DepartmentId_Standard",
                table: "Documents");

            migrationBuilder.AlterColumn<string>(
                name: "Standard",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            // Restore the original computed column.
            migrationBuilder.AddColumn<string>(
                name: "StandardKey",
                table: "Documents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                computedColumnSql:
                    "ISNULL(CONVERT(nvarchar(100), [Standard]), N'')",
                stored: true);

            // Restore the original unique index.
            migrationBuilder.CreateIndex(
                name: "UX_Documents_DocumentNo_Type_Department_Standard",
                table: "Documents",
                columns: new[]
                {
                    "DocumentNo",
                    "DocumentTypeId",
                    "DepartmentId",
                    "StandardKey"
                },
                unique: true);

            migrationBuilder.AlterColumn<string>(
                name: "Remarks",
                table: "TestingOrMeasuringInstruments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "InstrumentSlNum",
                table: "TestingOrMeasuringInstruments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "InstrumentRange",
                table: "TestingOrMeasuringInstruments",
                type: "nvarchar(75)",
                maxLength: 75,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(75)",
                oldMaxLength: 75,
                oldNullable: true);
        }
    }
}