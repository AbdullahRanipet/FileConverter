using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileConverter.Migrations
{
    public partial class BackfillMembers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // This migration only updates data, not schema.
            // We'll deserialize MemberJson for existing members and populate new columns if empty.
            migrationBuilder.Sql(@"
                UPDATE Members
                SET FirstName = COALESCE(FirstName, JSON_VALUE(MemberJson, '$.FirstName')),
                    LastName = COALESCE(LastName, JSON_VALUE(MemberJson, '$.LastName')),
                    FirstNameEn = COALESCE(FirstNameEn, JSON_VALUE(MemberJson, '$.FirstNameEn')),
                    LastNameEn = COALESCE(LastNameEn, JSON_VALUE(MemberJson, '$.LastNameEn')),
                    PassportNumber = COALESCE(PassportNumber, JSON_VALUE(MemberJson, '$.PassportNumber')),
                    EmiratesIDNumber = COALESCE(EmiratesIDNumber, JSON_VALUE(MemberJson, '$.EmiratesIDNumber')),
                    ContactNumber = COALESCE(ContactNumber, JSON_VALUE(MemberJson, '$.ContactNumber')),
                    Nationality = COALESCE(Nationality, JSON_VALUE(MemberJson, '$.Nationality'))
                WHERE MemberJson IS NOT NULL;
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No-op - data backfill cannot be safely reverted.
        }
    }
}
