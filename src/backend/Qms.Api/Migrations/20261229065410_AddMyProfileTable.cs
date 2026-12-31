
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qms.Api.Migrations
{
    public partial class AddMyProfileTable : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MyProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),

                    UserId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    ProfilePhotoPath = table.Column<string>(
                        type: "nvarchar(255)",
                        maxLength: 255,
                        nullable: true),

                    ProfilePhotoContentType = table.Column<string>(
                        type: "nvarchar(100)",
                        maxLength: 100,
                        nullable: true),

                    InAppNotifications = table.Column<bool>(
                        type: "bit",
                        nullable: false,
                        defaultValue: true),

                    Theme = table.Column<string>(
                        type: "nvarchar(20)",
                        maxLength: 20,
                        nullable: false,
                        defaultValue: "System")
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_MyProfiles",
                        x => x.Id);

                    table.ForeignKey(
                        name: "FK_MyProfiles_AppUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MyProfiles_UserId",
                table: "MyProfiles",
                column: "UserId",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MyProfiles");
        }
    }
}
