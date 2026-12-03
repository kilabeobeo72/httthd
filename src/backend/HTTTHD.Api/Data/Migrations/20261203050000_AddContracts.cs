using System;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <summary>US-03: currencies (VND, USD, EUR seeded) and draft contracts.</summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261203050000_AddContracts")]
    public partial class AddContracts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Currencies",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Currencies", x => x.Code);
                });

            migrationBuilder.InsertData(
                table: "Currencies",
                columns: new[] { "Code", "IsActive", "Name" },
                values: new object[,]
                {
                    { "EUR", true, "Euro" },
                    { "USD", true, "Đô la Mỹ" },
                    { "VND", true, "Việt Nam đồng" }
                });

            migrationBuilder.CreateTable(
                name: "Contracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Value = table.Column<long>(type: "bigint", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    PaymentTerms = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ServiceTerms = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    PaymentPeriods = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contracts", x => x.Id);
                    table.CheckConstraint("CK_Contracts_Value", "\"Value\" > 0");
                    table.CheckConstraint("CK_Contracts_PaymentPeriods", "\"PaymentPeriods\" > 0");
                    table.CheckConstraint("CK_Contracts_Dates", "\"StartDate\" <= \"EndDate\"");
                    table.CheckConstraint("CK_Contracts_Status",
                        "\"Status\" IN ('Draft', 'RevisionRequested', 'Submitted', 'Rejected', 'Approved', 'Active', 'Cancelled', 'Expired')");
                    table.ForeignKey(
                        name: "FK_Contracts_Currencies_CurrencyCode",
                        column: x => x.CurrencyCode,
                        principalTable: "Currencies",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Contracts_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Contracts_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(name: "IX_Contracts_Code", table: "Contracts", column: "Code", unique: true);
            migrationBuilder.CreateIndex(name: "IX_Contracts_CurrencyCode", table: "Contracts", column: "CurrencyCode");
            migrationBuilder.CreateIndex(name: "IX_Contracts_CustomerId", table: "Contracts", column: "CustomerId");
            migrationBuilder.CreateIndex(
                name: "IX_Contracts_OwnerAccountId_CreatedAtUtc",
                table: "Contracts",
                columns: new[] { "OwnerAccountId", "CreatedAtUtc" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Contracts");
            migrationBuilder.DropTable(name: "Currencies");
        }
    }
}
