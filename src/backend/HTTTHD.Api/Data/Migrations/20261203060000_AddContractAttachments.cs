using System;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <summary>US-03: metadata of contract PDFs (bytes are stored outside the database).</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261203060000_AddContractAttachments")]
    public partial class AddContractAttachments : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContractAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    UploadedByAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RemovedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RemovedByAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReplacedByAttachmentId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractAttachments", x => x.Id);
                    table.CheckConstraint("CK_ContractAttachments_Size", "\"SizeBytes\" > 0 AND \"SizeBytes\" <= 10485760");
                    table.ForeignKey(
                        name: "FK_ContractAttachments_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContractAttachments_UserAccounts_RemovedByAccountId",
                        column: x => x.RemovedByAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContractAttachments_UserAccounts_UploadedByAccountId",
                        column: x => x.UploadedByAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContractAttachments_ContractId_RemovedAtUtc",
                table: "ContractAttachments",
                columns: new[] { "ContractId", "RemovedAtUtc" });
            migrationBuilder.CreateIndex(
                name: "IX_ContractAttachments_RemovedByAccountId",
                table: "ContractAttachments",
                column: "RemovedByAccountId");
            migrationBuilder.CreateIndex(
                name: "IX_ContractAttachments_StorageKey",
                table: "ContractAttachments",
                column: "StorageKey",
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_ContractAttachments_UploadedByAccountId",
                table: "ContractAttachments",
                column: "UploadedByAccountId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ContractAttachments");
        }
    }
}
