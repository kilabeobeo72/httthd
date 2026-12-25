using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PackageB_PricingAndVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PriceLists",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ServiceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    TaxRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    SupersedesId = table.Column<Guid>(type: "uuid", nullable: true),
                    UsedInPayment = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceLists", x => x.Id);
                    table.CheckConstraint("CK_PriceLists_Dates", "\"EffectiveFrom\" <= \"EffectiveTo\"");
                    table.CheckConstraint("CK_PriceLists_Price", "\"UnitPrice\" >= 0 AND \"TaxRate\" >= 0 AND \"TaxRate\" <= 100");
                    table.CheckConstraint("CK_PriceLists_Scope", "(\"CustomerId\" IS NOT NULL OR \"ContractId\" IS NOT NULL)");
                    table.CheckConstraint("CK_PriceLists_Status", "\"Status\" IN ('Draft','Submitted','Approved','Rejected','RevisionRequested','Superseded')");
                    table.ForeignKey(
                        name: "FK_PriceLists_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PriceLists_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PriceLists_PriceLists_SupersedesId",
                        column: x => x.SupersedesId,
                        principalTable: "PriceLists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PriceLists_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VolumeEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ServiceName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    SourceDocument = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ConfirmedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ConfirmedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LockedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReservedPaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VolumeEntries", x => x.Id);
                    table.CheckConstraint("CK_VolumeEntries_Dates", "\"PeriodStart\" <= \"PeriodEnd\"");
                    table.CheckConstraint("CK_VolumeEntries_Quantity", "\"Quantity\" >= 0");
                    table.CheckConstraint("CK_VolumeEntries_Status", "\"Status\" IN ('Draft','Confirmed','Locked')");
                    table.ForeignKey(
                        name: "FK_VolumeEntries_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VolumeEntries_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VolumeEntries_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "WorkflowDocumentTypes",
                columns: new[] { "Code", "IsEnabled", "Name", "Version" },
                values: new object[] { "PriceList", true, "Bảng giá", 1 });

            migrationBuilder.CreateIndex(
                name: "IX_PriceLists_Code",
                table: "PriceLists",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceLists_ContractId_ServiceCode_EffectiveFrom_EffectiveTo",
                table: "PriceLists",
                columns: new[] { "ContractId", "ServiceCode", "EffectiveFrom", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_PriceLists_CustomerId_ServiceCode_EffectiveFrom_EffectiveTo",
                table: "PriceLists",
                columns: new[] { "CustomerId", "ServiceCode", "EffectiveFrom", "EffectiveTo" });

            migrationBuilder.CreateIndex(
                name: "IX_PriceLists_OwnerAccountId",
                table: "PriceLists",
                column: "OwnerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceLists_SupersedesId",
                table: "PriceLists",
                column: "SupersedesId");

            migrationBuilder.CreateIndex(
                name: "IX_VolumeEntries_Code",
                table: "VolumeEntries",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VolumeEntries_ContractId_ServiceCode_PeriodStart_PeriodEnd",
                table: "VolumeEntries",
                columns: new[] { "ContractId", "ServiceCode", "PeriodStart", "PeriodEnd" });

            migrationBuilder.CreateIndex(
                name: "IX_VolumeEntries_CustomerId",
                table: "VolumeEntries",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_VolumeEntries_OwnerAccountId",
                table: "VolumeEntries",
                column: "OwnerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_VolumeEntries_Status_PeriodStart_PeriodEnd",
                table: "VolumeEntries",
                columns: new[] { "Status", "PeriodStart", "PeriodEnd" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PriceLists");

            migrationBuilder.DropTable(
                name: "VolumeEntries");

            migrationBuilder.DeleteData(
                table: "WorkflowDocumentTypes",
                keyColumn: "Code",
                keyValue: "PriceList");
        }
    }
}
