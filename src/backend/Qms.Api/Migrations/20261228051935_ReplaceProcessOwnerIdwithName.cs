using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qms.Api.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceProcessOwnerIdwithName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DCRRequests_AppUsers_ProcessOwnerId",
                table: "DCRRequests");

            migrationBuilder.DropIndex(
                name: "IX_DCRRequests_ProcessOwnerId",
                table: "DCRRequests");

            migrationBuilder.DropColumn(
                name: "ProcessOwnerId",
                table: "DCRRequests");

            migrationBuilder.AddColumn<string>(
                name: "ProcessOwnerName",
                table: "DCRRequests",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProcessOwnerName",
                table: "DCRRequests");

            migrationBuilder.AddColumn<int>(
                name: "ProcessOwnerId",
                table: "DCRRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DCRRequests_ProcessOwnerId",
                table: "DCRRequests",
                column: "ProcessOwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_DCRRequests_AppUsers_ProcessOwnerId",
                table: "DCRRequests",
                column: "ProcessOwnerId",
                principalTable: "AppUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
