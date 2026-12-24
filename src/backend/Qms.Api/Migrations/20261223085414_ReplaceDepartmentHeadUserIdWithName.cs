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
            migrationBuilder.DropForeignKey(
                name: "FK_QMSDepartments_AppUsers_DepartmentHeadUserId",
                table: "QMSDepartments");

            migrationBuilder.DropIndex(
                name: "IX_QMSDepartments_DepartmentHeadUserId",
                table: "QMSDepartments");

            migrationBuilder.DropColumn(
                name: "DepartmentHeadUserId",
                table: "QMSDepartments");

            migrationBuilder.AddColumn<string>(
                name: "DepartmentHeadName",
                table: "QMSDepartments",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DepartmentHeadName",
                table: "QMSDepartments");

            migrationBuilder.AddColumn<int>(
                name: "DepartmentHeadUserId",
                table: "QMSDepartments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_QMSDepartments_DepartmentHeadUserId",
                table: "QMSDepartments",
                column: "DepartmentHeadUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_QMSDepartments_AppUsers_DepartmentHeadUserId",
                table: "QMSDepartments",
                column: "DepartmentHeadUserId",
                principalTable: "AppUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
