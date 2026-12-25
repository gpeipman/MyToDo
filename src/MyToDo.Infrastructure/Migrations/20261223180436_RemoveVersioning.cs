using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyToDo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "TaskLists");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Subtasks");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "Tasks",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "TaskLists",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                table: "Subtasks",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }
    }
}
