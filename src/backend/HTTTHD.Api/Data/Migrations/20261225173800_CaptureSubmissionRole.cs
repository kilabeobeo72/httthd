using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HTTTHD.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CaptureSubmissionRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SubmittedByRoleName",
                table: "ApprovalInstances",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SubmittedByRoleName",
                table: "ApprovalInstances");
        }
    }
}
