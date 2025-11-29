using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileConverter.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UnifiedNumber",
                table: "PersonRecords",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastNameEn",
                table: "PersonRecords",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "PersonRecords",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonRecords_FirstName",
                table: "PersonRecords",
                column: "FirstName");

            migrationBuilder.CreateIndex(
                name: "IX_PersonRecords_LastNameEn",
                table: "PersonRecords",
                column: "LastNameEn");

            migrationBuilder.CreateIndex(
                name: "IX_PersonRecords_TransactionDate",
                table: "PersonRecords",
                column: "TransactionDate");

            migrationBuilder.CreateIndex(
                name: "IX_PersonRecords_UnifiedNumber",
                table: "PersonRecords",
                column: "UnifiedNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PersonRecords_FirstName",
                table: "PersonRecords");

            migrationBuilder.DropIndex(
                name: "IX_PersonRecords_LastNameEn",
                table: "PersonRecords");

            migrationBuilder.DropIndex(
                name: "IX_PersonRecords_TransactionDate",
                table: "PersonRecords");

            migrationBuilder.DropIndex(
                name: "IX_PersonRecords_UnifiedNumber",
                table: "PersonRecords");

            migrationBuilder.AlterColumn<string>(
                name: "UnifiedNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);
        }
    }
}
