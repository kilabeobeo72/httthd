using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMessagePosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_ConversationId_CreatedAtUtc",
                table: "Messages");

            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "Messages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                WITH numbered AS (
                    SELECT "Id",
                           (ROW_NUMBER() OVER (
                               PARTITION BY "ConversationId"
                               ORDER BY "CreatedAtUtc", CASE WHEN "Role" = 'user' THEN 0 ELSE 1 END, "Id"
                           ) - 1)::integer AS position
                    FROM "Messages"
                )
                UPDATE "Messages" AS message
                SET "Position" = numbered.position
                FROM numbered
                WHERE message."Id" = numbered."Id";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ConversationId_Position",
                table: "Messages",
                columns: new[] { "ConversationId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_ConversationId_Position",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "Messages");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ConversationId_CreatedAtUtc",
                table: "Messages",
                columns: new[] { "ConversationId", "CreatedAtUtc" });
        }
    }
}
