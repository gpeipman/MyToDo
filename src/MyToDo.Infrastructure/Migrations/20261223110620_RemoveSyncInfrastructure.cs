using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyToDo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSyncInfrastructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProcessedOperations");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_OwnerId_UpdatedAtUtc",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_TaskLists_OwnerId_UpdatedAtUtc",
                table: "TaskLists");

            migrationBuilder.DropIndex(
                name: "IX_Subtasks_OwnerId_UpdatedAtUtc",
                table: "Subtasks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcessedOperations",
                columns: table => new
                {
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessedOperations", x => new { x.OwnerId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcessedOperations_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedOperations_OwnerId",
                table: "ProcessedOperations",
                column: "OwnerId");
        }
    }
}
