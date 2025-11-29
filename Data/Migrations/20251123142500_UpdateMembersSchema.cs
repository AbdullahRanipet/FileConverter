using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileConverter.Data.Migrations
{
    public partial class UpdateMembersSchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add new columns
            migrationBuilder.AddColumn<int>(name: "PolicyType", table: "Members", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "PolicyOwnerType", table: "Members", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "VisaFileNo", table: "Members", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "BirthCertNo", table: "Members", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "FullNameAr", table: "Members", type: "nvarchar(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "FirstNameAr", table: "Members", type: "nvarchar(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MiddleNameAr", table: "Members", type: "nvarchar(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>(name: "LastNameAr", table: "Members", type: "nvarchar(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<int>(name: "MaritalStatus", table: "Members", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "RelationWithSponsor", table: "Members", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "MemberType", table: "Members", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "SponsorIDNo", table: "Members", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "SponsorIDType", table: "Members", type: "nvarchar(50)", maxLength: 50, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MembershipCardNo", table: "Members", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "ClassName", table: "Members", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "OccupationDesc", table: "Members", type: "nvarchar(250)", maxLength: 250, nullable: true);
            migrationBuilder.AddColumn<int>(name: "EmiratesOfVisaCode", table: "Members", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "EmiratesOfLivingCode", table: "Members", type: "int", nullable: true);

            // Remove Relationship column if exists
            try
            {
                migrationBuilder.DropColumn(name: "Relationship", table: "Members");
            }
            catch { }
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revert changes
            migrationBuilder.AddColumn<string>(name: "Relationship", table: "Members", type: "nvarchar(max)", nullable: true);

            migrationBuilder.DropColumn(name: "PolicyType", table: "Members");
            migrationBuilder.DropColumn(name: "PolicyOwnerType", table: "Members");
            migrationBuilder.DropColumn(name: "VisaFileNo", table: "Members");
            migrationBuilder.DropColumn(name: "BirthCertNo", table: "Members");
            migrationBuilder.DropColumn(name: "FullNameAr", table: "Members");
            migrationBuilder.DropColumn(name: "FirstNameAr", table: "Members");
            migrationBuilder.DropColumn(name: "MiddleNameAr", table: "Members");
            migrationBuilder.DropColumn(name: "LastNameAr", table: "Members");
            migrationBuilder.DropColumn(name: "MaritalStatus", table: "Members");
            migrationBuilder.DropColumn(name: "RelationWithSponsor", table: "Members");
            migrationBuilder.DropColumn(name: "MemberType", table: "Members");
            migrationBuilder.DropColumn(name: "SponsorIDNo", table: "Members");
            migrationBuilder.DropColumn(name: "SponsorIDType", table: "Members");
            migrationBuilder.DropColumn(name: "MembershipCardNo", table: "Members");
            migrationBuilder.DropColumn(name: "ClassName", table: "Members");
            migrationBuilder.DropColumn(name: "OccupationDesc", table: "Members");
            migrationBuilder.DropColumn(name: "EmiratesOfVisaCode", table: "Members");
            migrationBuilder.DropColumn(name: "EmiratesOfLivingCode", table: "Members");
        }
    }
}
