using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarket.Migrations
{
    /// <inheritdoc />
    public partial class ReviewUniquePerUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ListingId",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ListingId_UserId",
                table: "Reviews",
                columns: new[] { "ListingId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_ListingId_UserId",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ListingId",
                table: "Reviews",
                column: "ListingId");
        }
    }
}
