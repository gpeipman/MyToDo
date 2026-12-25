using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyToDo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveListOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaskLists_OwnerId_Position",
                table: "TaskLists");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "TaskLists");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Position",
                table: "TaskLists",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.CreateIndex(
                name: "IX_TaskLists_OwnerId_Position",
                table: "TaskLists",
                columns: new[] { "OwnerId", "Position" });
        }
    }
}
