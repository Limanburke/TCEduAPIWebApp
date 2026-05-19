using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TCEduAPIWebApp.Migrations
{
    /// <inheritdoc />
    public partial class AddAssigneeToUserStory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssigneeId",
                table: "UserStories",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserStories_AssigneeId",
                table: "UserStories",
                column: "AssigneeId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserStories_AspNetUsers_AssigneeId",
                table: "UserStories",
                column: "AssigneeId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserStories_AspNetUsers_AssigneeId",
                table: "UserStories");

            migrationBuilder.DropIndex(
                name: "IX_UserStories_AssigneeId",
                table: "UserStories");

            migrationBuilder.DropColumn(
                name: "AssigneeId",
                table: "UserStories");
        }
    }
}
