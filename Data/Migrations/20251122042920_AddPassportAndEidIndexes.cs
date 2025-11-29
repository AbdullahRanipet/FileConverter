using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileConverter.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPassportAndEidIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "PassportNumber",
                table: "PersonRecords",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EmiratesIDNumber",
                table: "PersonRecords",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonRecords_EmiratesIDNumber",
                table: "PersonRecords",
                column: "EmiratesIDNumber");

            migrationBuilder.CreateIndex(
                name: "IX_PersonRecords_PassportNumber",
                table: "PersonRecords",
                column: "PassportNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PersonRecords_EmiratesIDNumber",
                table: "PersonRecords");

            migrationBuilder.DropIndex(
                name: "IX_PersonRecords_PassportNumber",
                table: "PersonRecords");

            migrationBuilder.AlterColumn<string>(
                name: "PassportNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EmiratesIDNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);
        }
    }
}
