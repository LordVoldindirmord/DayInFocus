using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayInFocus.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddInterestOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "EmailIndex",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "OnboardingCompletedAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true);

            // Заполняем только пропуски. Существующие флаги и веса не меняются.
            migrationBuilder.Sql("""
                INSERT INTO "UserInterests" ("UserId", "NewsTopicId", "IsSelected", "Weight")
                SELECT u."Id", t."Id", FALSE, 0
                FROM "AspNetUsers" u CROSS JOIN "NewsTopics" t
                ON CONFLICT ("UserId", "NewsTopicId") DO NOTHING;

                CREATE FUNCTION add_interests_for_news_topic() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    INSERT INTO "UserInterests" ("UserId", "NewsTopicId", "IsSelected", "Weight")
                    SELECT "Id", NEW."Id", FALSE, 0 FROM "AspNetUsers"
                    ON CONFLICT ("UserId", "NewsTopicId") DO NOTHING;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER add_interests_after_topic_insert
                AFTER INSERT ON "NewsTopics"
                FOR EACH ROW EXECUTE FUNCTION add_interests_for_news_topic();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER add_interests_after_topic_insert ON "NewsTopics";
                DROP FUNCTION add_interests_for_news_topic();
                """);

            migrationBuilder.DropIndex(
                name: "EmailIndex",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "OnboardingCompletedAt",
                table: "AspNetUsers");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");
        }
    }
}