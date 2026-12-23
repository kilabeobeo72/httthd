using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PaymentStatements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PaymentStatements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OriginalId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReplacedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OpenChangeId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    MoneyScale = table.Column<int>(type: "integer", nullable: false),
                    RoundingMode = table.Column<string>(type: "text", nullable: false),
                    Net = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    Tax = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SigningStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    ReconciledVersion = table.Column<int>(type: "integer", nullable: true),
                    ReconciledBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ReconciledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentStatements", x => x.Id);
                    table.CheckConstraint("CK_Payments_Amounts", "\"Net\" >= 0 AND \"Tax\" >= 0 AND \"Total\" = \"Net\" + \"Tax\"");
                    table.CheckConstraint("CK_Payments_Kind", "(\"Kind\" = 'Original' AND \"OriginalId\" IS NULL) OR (\"Kind\" = 'Adjustment' AND \"OriginalId\" IS NOT NULL)");
                    table.CheckConstraint("CK_Payments_Period", "\"PeriodStart\" <= \"PeriodEnd\"");
                    table.ForeignKey(
                        name: "FK_PaymentStatements_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentStatements_PaymentStatements_OriginalId",
                        column: x => x.OriginalId,
                        principalTable: "PaymentStatements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentStatements_PaymentStatements_ReplacedById",
                        column: x => x.ReplacedById,
                        principalTable: "PaymentStatements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentStatements_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentStatements_UserAccounts_ReconciledBy",
                        column: x => x.ReconciledBy,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentCancellationRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    OriginalPaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentCancellationRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentCancellationRequests_PaymentStatements_OriginalPayme~",
                        column: x => x.OriginalPaymentId,
                        principalTable: "PaymentStatements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentCancellationRequests_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentStatementLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    SourceLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ServiceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    IsIncluded = table.Column<bool>(type: "boolean", nullable: false),
                    PriceVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    VolumeConfirmationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VolumeRevision = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OriginalQuantity = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    OriginalUnitPrice = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    TaxRate = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false),
                    Net = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    Tax = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentStatementLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentStatementLines_PaymentStatements_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "PaymentStatements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Administrators could configure these codes before the payment module was installed.
            migrationBuilder.Sql("""
                INSERT INTO "WorkflowDocumentTypes" ("Code", "IsEnabled", "Name", "Version") VALUES
                    ('PaymentAdjustment', true, 'Điều chỉnh bảng thanh toán', 1),
                    ('PaymentCancellation', true, 'Yêu cầu hủy bảng thanh toán', 1),
                    ('PaymentStatement', true, 'Bảng thanh toán', 1)
                ON CONFLICT ("Code") DO NOTHING;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentCancellationRequests_Code",
                table: "PaymentCancellationRequests",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentCancellationRequests_OriginalPaymentId",
                table: "PaymentCancellationRequests",
                column: "OriginalPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentCancellationRequests_OwnerAccountId",
                table: "PaymentCancellationRequests",
                column: "OwnerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatementLines_PaymentId_Order",
                table: "PaymentStatementLines",
                columns: new[] { "PaymentId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatementLines_PaymentId_SourceLineId",
                table: "PaymentStatementLines",
                columns: new[] { "PaymentId", "SourceLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_Code",
                table: "PaymentStatements",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_ContractId",
                table: "PaymentStatements",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_OriginalId",
                table: "PaymentStatements",
                column: "OriginalId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_OwnerAccountId_UpdatedAtUtc",
                table: "PaymentStatements",
                columns: new[] { "OwnerAccountId", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_ReconciledBy",
                table: "PaymentStatements",
                column: "ReconciledBy");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_ReplacedById",
                table: "PaymentStatements",
                column: "ReplacedById");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentStatements_SourceSnapshotId",
                table: "PaymentStatements",
                column: "SourceSnapshotId",
                unique: true,
                filter: "\"Kind\" = 'Original'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentCancellationRequests");

            migrationBuilder.DropTable(
                name: "PaymentStatementLines");

            migrationBuilder.DropTable(
                name: "PaymentStatements");

            // Keep shared workflow configuration, including codes that predated this module.
        }
    }
}
