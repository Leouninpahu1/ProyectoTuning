using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace turning.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoleAssignmentAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoleAssignmentAuditEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NewRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleAssignmentAuditEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoleAssignmentAuditEntries_UserAccounts_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RoleAssignmentAuditEntries_UserAccounts_TargetUserId",
                        column: x => x.TargetUserId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RoleAssignmentAuditEntries_ActorUserId",
                table: "RoleAssignmentAuditEntries",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RoleAssignmentAuditEntries_TargetUserId_OccurredAtUtc",
                table: "RoleAssignmentAuditEntries",
                columns: new[] { "TargetUserId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoleAssignmentAuditEntries");
        }
    }
}
