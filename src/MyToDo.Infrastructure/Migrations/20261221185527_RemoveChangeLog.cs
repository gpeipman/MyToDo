using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyToDo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveChangeLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChangeLog");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_OwnerId_UpdatedAtUtc",
                table: "Tasks",
                columns: new[] { "OwnerId", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TaskLists_OwnerId_UpdatedAtUtc",
                table: "TaskLists",
                columns: new[] { "OwnerId", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Subtasks_OwnerId_UpdatedAtUtc",
                table: "Subtasks",
                columns: new[] { "OwnerId", "UpdatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_OwnerId_UpdatedAtUtc",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_TaskLists_OwnerId_UpdatedAtUtc",
                table: "TaskLists");

            migrationBuilder.DropIndex(
                name: "IX_Subtasks_OwnerId_UpdatedAtUtc",
                table: "Subtasks");

            migrationBuilder.CreateTable(
                name: "ChangeLog",
                columns: table => new
                {
                    Sequence = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EntityVersion = table.Column<long>(type: "bigint", nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangeLog", x => x.Sequence);
                    table.ForeignKey(
                        name: "FK_ChangeLog_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLog_OwnerId_EntityId_EntityVersion",
                table: "ChangeLog",
                columns: new[] { "OwnerId", "EntityId", "EntityVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLog_OwnerId_Sequence",
                table: "ChangeLog",
                columns: new[] { "OwnerId", "Sequence" });
        }
    }
}
