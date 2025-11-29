using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;

#nullable disable

namespace HealthCareAPI.Data.Migrations
{
    public partial class MakeContactNumberNullableAndBackfill : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Alter ContactNumber to allow nulls
            migrationBuilder.AlterColumn<string>(
                name: "ContactNumber",
                table: "Members",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            // Backfill contact numbers from MemberJson where ContactNumber is null or empty
            // Use a safe UPDATE selecting JSON_VALUE -- this handles simple JSON key names like "ContactNumber" or "Mobile".
            migrationBuilder.Sql(@"
                UPDATE Members
                SET ContactNumber = COALESCE(NULLIF(ContactNumber, ''), COALESCE(JSON_VALUE(MemberJson, '$.ContactNumber'), JSON_VALUE(MemberJson, '$.Mobile'), JSON_VALUE(MemberJson, '$.Phone')))
                WHERE (ContactNumber IS NULL OR ContactNumber = '') AND MemberJson IS NOT NULL;
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // revert nullable change
            migrationBuilder.AlterColumn<string>(
                name: "ContactNumber",
                table: "Members",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);
        }
    }
}
