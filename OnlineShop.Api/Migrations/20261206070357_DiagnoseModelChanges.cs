using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Api.Migrations
{
    /// <inheritdoc />
    public partial class DiagnoseModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmailToken_Users_UserId",
                table: "EmailToken");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EmailToken",
                table: "EmailToken");

            migrationBuilder.RenameTable(
                name: "EmailToken",
                newName: "EmailTokens");

            migrationBuilder.RenameIndex(
                name: "IX_EmailToken_UserId_Purpose_CreatedAt",
                table: "EmailTokens",
                newName: "IX_EmailTokens_UserId_Purpose_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_EmailToken_TokenHash",
                table: "EmailTokens",
                newName: "IX_EmailTokens_TokenHash");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EmailTokens",
                table: "EmailTokens",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EmailTokens_Users_UserId",
                table: "EmailTokens",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmailTokens_Users_UserId",
                table: "EmailTokens");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EmailTokens",
                table: "EmailTokens");

            migrationBuilder.RenameTable(
                name: "EmailTokens",
                newName: "EmailToken");

            migrationBuilder.RenameIndex(
                name: "IX_EmailTokens_UserId_Purpose_CreatedAt",
                table: "EmailToken",
                newName: "IX_EmailToken_UserId_Purpose_CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_EmailTokens_TokenHash",
                table: "EmailToken",
                newName: "IX_EmailToken_TokenHash");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EmailToken",
                table: "EmailToken",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EmailToken_Users_UserId",
                table: "EmailToken",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
