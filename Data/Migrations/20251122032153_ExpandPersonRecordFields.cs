using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HealthCareAPI.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExpandPersonRecordFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UnifiedNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "PassportNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "LastNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "FirstNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "EmiratesIDNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "BirthDate",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CityCode",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstNameAr",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastNameAr",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MemberJson",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MiddleNameAr",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MiddleNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nationality",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalityCode",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RawXml",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SponsorNameAr",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SponsorNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SponsorNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "City",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "CityCode",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "ContactNumber",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "FirstNameAr",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "LastNameAr",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "MemberJson",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "MiddleNameAr",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "MiddleNameEn",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "Nationality",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "NationalityCode",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "RawXml",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "SponsorNameAr",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "SponsorNameEn",
                table: "PersonRecords");

            migrationBuilder.DropColumn(
                name: "SponsorNumber",
                table: "PersonRecords");

            migrationBuilder.AlterColumn<string>(
                name: "UnifiedNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PassportNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstNameEn",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EmiratesIDNumber",
                table: "PersonRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }
    }
}
