using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditTarget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TargetId",
                table: "AuditRecords",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetType",
                table: "AuditRecords",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE "AuditRecords"
                SET "TargetType" = CASE WHEN "TargetAccountId" IS NULL THEN 'System' ELSE 'Account' END,
                    "TargetId" = "TargetAccountId";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AuditRecords_TargetType_TargetId_OccurredAtUtc",
                table: "AuditRecords",
                columns: new[] { "TargetType", "TargetId", "OccurredAtUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_AuditRecords_TargetType",
                table: "AuditRecords",
                sql: "\"TargetType\" <> ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AuditRecords_TargetType_TargetId_OccurredAtUtc",
                table: "AuditRecords");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AuditRecords_TargetType",
                table: "AuditRecords");

            migrationBuilder.DropColumn(
                name: "TargetId",
                table: "AuditRecords");

            migrationBuilder.DropColumn(
                name: "TargetType",
                table: "AuditRecords");
        }
    }
}
