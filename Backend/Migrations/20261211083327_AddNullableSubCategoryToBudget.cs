using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyApiProject.Migrations
{
    /// <inheritdoc />
    public partial class AddNullableSubCategoryToBudget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SubCategoryId",
                table: "Budgets",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_SubCategoryId",
                table: "Budgets",
                column: "SubCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Budgets_SubCategories_SubCategoryId",
                table: "Budgets",
                column: "SubCategoryId",
                principalTable: "SubCategories",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Budgets_SubCategories_SubCategoryId",
                table: "Budgets");

            migrationBuilder.DropIndex(
                name: "IX_Budgets_SubCategoryId",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "SubCategoryId",
                table: "Budgets");
        }
    }
}
