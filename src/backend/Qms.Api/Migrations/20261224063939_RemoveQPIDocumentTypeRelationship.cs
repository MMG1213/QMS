using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qms.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveQPIDocumentTypeRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QualityPerformanceIndex_DocumentTypes_DocumentTypeId",
                table: "QualityPerformanceIndex");

            migrationBuilder.DropIndex(
                name: "IX_QualityPerformanceIndex_DocumentTypeId",
                table: "QualityPerformanceIndex");

            migrationBuilder.DropColumn(
                name: "DocumentTypeId",
                table: "QualityPerformanceIndex");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "CommissionedOn",
                table: "MachinesLists",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException(
                "This migration cannot be safely reversed automatically. " +
                "Restore the database from a backup to recover the original QPI DocumentTypeId values.");
        }
    }
}
