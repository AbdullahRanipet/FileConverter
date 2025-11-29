using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileConverter.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUploadedByToUploadedFile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Extension",
                table: "UploadedFiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UploadedByEmail",
                table: "UploadedFiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UploadedById",
                table: "UploadedFiles",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Extension",
                table: "UploadedFiles");

            migrationBuilder.DropColumn(
                name: "UploadedByEmail",
                table: "UploadedFiles");

            migrationBuilder.DropColumn(
                name: "UploadedById",
                table: "UploadedFiles");
        }
    }
}
