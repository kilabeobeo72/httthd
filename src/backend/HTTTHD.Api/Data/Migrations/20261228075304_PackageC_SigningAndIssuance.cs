using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PackageC_SigningAndIssuance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SigningSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DocumentVersion = table.Column<int>(type: "integer", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedById = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SignerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SignerEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    ProviderCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ExternalTransactionId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    SigningUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FailureReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PayloadFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    PayloadSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PayloadStorageKey = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SignedArtifactHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SentAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SigningSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SigningSessions_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SigningSessions_UserAccounts_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentIssuances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IssuanceNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DocumentVersion = table.Column<int>(type: "integer", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    SigningSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    IssuedById = table.Column<Guid>(type: "uuid", nullable: false),
                    IssuedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ArtifactFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ArtifactContentType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ArtifactSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    ArtifactSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ArchiveStorageKey = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentIssuances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentIssuances_SigningSessions_SigningSessionId",
                        column: x => x.SigningSessionId,
                        principalTable: "SigningSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentIssuances_UserAccounts_IssuedById",
                        column: x => x.IssuedById,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentIssuances_UserAccounts_OwnerAccountId",
                        column: x => x.OwnerAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SigningCallbackReceipts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CallbackEventId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SigningCallbackReceipts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SigningCallbackReceipts_SigningSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "SigningSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentIssuances_DocumentType_DocumentId",
                table: "DocumentIssuances",
                columns: new[] { "DocumentType", "DocumentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentIssuances_IssuanceNumber",
                table: "DocumentIssuances",
                column: "IssuanceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentIssuances_IssuedAtUtc",
                table: "DocumentIssuances",
                column: "IssuedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentIssuances_IssuedById",
                table: "DocumentIssuances",
                column: "IssuedById");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentIssuances_OwnerAccountId",
                table: "DocumentIssuances",
                column: "OwnerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentIssuances_SigningSessionId",
                table: "DocumentIssuances",
                column: "SigningSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SigningCallbackReceipts_ProviderCode_CallbackEventId",
                table: "SigningCallbackReceipts",
                columns: new[] { "ProviderCode", "CallbackEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SigningCallbackReceipts_SessionId",
                table: "SigningCallbackReceipts",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_SigningSessions_Code",
                table: "SigningSessions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SigningSessions_DocumentType_DocumentId",
                table: "SigningSessions",
                columns: new[] { "DocumentType", "DocumentId" },
                unique: true,
                filter: "\"Status\" IN ('WaitingToSend', 'Signing', 'Signed')");

            migrationBuilder.CreateIndex(
                name: "IX_SigningSessions_OwnerAccountId",
                table: "SigningSessions",
                column: "OwnerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_SigningSessions_ProviderCode_ExternalTransactionId",
                table: "SigningSessions",
                columns: new[] { "ProviderCode", "ExternalTransactionId" },
                unique: true,
                filter: "\"ExternalTransactionId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SigningSessions_RequestedById",
                table: "SigningSessions",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_SigningSessions_Status_UpdatedAtUtc",
                table: "SigningSessions",
                columns: new[] { "Status", "UpdatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentIssuances");

            migrationBuilder.DropTable(
                name: "SigningCallbackReceipts");

            migrationBuilder.DropTable(
                name: "SigningSessions");
        }
    }
}
