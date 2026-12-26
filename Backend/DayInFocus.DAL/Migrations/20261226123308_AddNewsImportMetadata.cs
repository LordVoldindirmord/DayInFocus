using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayInFocus.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddNewsImportMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NewsArticles_NewsSourceId",
                table: "NewsArticles");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSuccessfulFetchAt",
                table: "NewsSources",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NewsArticles_NewsSourceId_ExternalKey",
                table: "NewsArticles",
                columns: new[] { "NewsSourceId", "ExternalKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NewsArticles_NewsSourceId_ExternalKey",
                table: "NewsArticles");

            migrationBuilder.DropColumn(
                name: "LastSuccessfulFetchAt",
                table: "NewsSources");

            migrationBuilder.CreateIndex(
                name: "IX_NewsArticles_NewsSourceId",
                table: "NewsArticles",
                column: "NewsSourceId");
        }
    }
}