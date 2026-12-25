using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContractLifecycleAndAddenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ContractAttachments_StorageKey",
                table: "ContractAttachments");

            migrationBuilder.AddColumn<DateOnly>(
                name: "EffectiveStartDate",
                table: "Contracts",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevisedFromId",
                table: "Contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Contracts" AS contract
                SET "EffectiveStartDate" = GREATEST(contract."StartDate", (
                    SELECT (MAX(instance."CompletedAtUtc") AT TIME ZONE 'Asia/Ho_Chi_Minh')::date
                    FROM "ApprovalInstances" AS instance
                    WHERE instance."DocumentType" = 'Contract' AND instance."DocumentId" = contract."Id"
                        AND instance."Status" = 'Approved'
                ))
                WHERE contract."Status" IN ('Approved', 'Active', 'Expired', 'Cancelled');
                """);

            migrationBuilder.CreateTable(
                name: "ContractChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RequestedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PaymentTerms = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ServicesJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractChanges_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContractChanges_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContractChanges_WorkflowDocumentTypes_DocumentType",
                        column: x => x.DocumentType,
                        principalTable: "WorkflowDocumentTypes",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO "WorkflowDocumentTypes" ("Code", "IsEnabled", "Name", "Version")
                VALUES ('ContractAddendum', TRUE, 'Phụ lục hợp đồng', 1),
                       ('ContractCancellation', TRUE, 'Yêu cầu hủy hợp đồng', 1)
                ON CONFLICT ("Code") DO NOTHING;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_RevisedFromId",
                table: "Contracts",
                column: "RevisedFromId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractAttachments_StorageKey",
                table: "ContractAttachments",
                column: "StorageKey");

            migrationBuilder.CreateIndex(
                name: "IX_ContractChanges_Code",
                table: "ContractChanges",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractChanges_ContractId_DocumentType_Status_EffectiveDate",
                table: "ContractChanges",
                columns: new[] { "ContractId", "DocumentType", "Status", "EffectiveDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ContractChanges_DocumentType",
                table: "ContractChanges",
                column: "DocumentType");

            migrationBuilder.CreateIndex(
                name: "IX_ContractChanges_OpenCancellation",
                table: "ContractChanges",
                column: "ContractId",
                unique: true,
                filter: "\"DocumentType\" = 'ContractCancellation' AND \"Status\" IN ('Submitted', 'Approved')");

            migrationBuilder.CreateIndex(
                name: "IX_ContractChanges_OwnerAccountId",
                table: "ContractChanges",
                column: "OwnerAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Contracts_RevisedFromId",
                table: "Contracts",
                column: "RevisedFromId",
                principalTable: "Contracts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Contracts_RevisedFromId",
                table: "Contracts");

            migrationBuilder.DropTable(
                name: "ContractChanges");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_RevisedFromId",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_ContractAttachments_StorageKey",
                table: "ContractAttachments");

            // Preserve workflow types and definitions that an administrator may have configured.

            migrationBuilder.DropColumn(
                name: "EffectiveStartDate",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "RevisedFromId",
                table: "Contracts");

            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "ContractAttachments" GROUP BY "StorageKey" HAVING count(*) > 1) THEN
                        CREATE INDEX "IX_ContractAttachments_StorageKey" ON "ContractAttachments" ("StorageKey");
                    ELSE
                        CREATE UNIQUE INDEX "IX_ContractAttachments_StorageKey" ON "ContractAttachments" ("StorageKey");
                    END IF;
                END $$;
                """);
        }
    }
}
