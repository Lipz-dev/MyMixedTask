using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthenticationAPI.Data.Migrations
{
    /// <inheritdoc />
    public partial class SecondMigrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_WorkPages_WorkPageId",
                table: "Users");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_WorkPages_WorkPageId",
                table: "Users",
                column: "WorkPageId",
                principalTable: "WorkPages",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_WorkPages_WorkPageId",
                table: "Users");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_WorkPages_WorkPageId",
                table: "Users",
                column: "WorkPageId",
                principalTable: "WorkPages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
