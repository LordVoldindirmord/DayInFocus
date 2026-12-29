using DayInFocus.DAL.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DayInFocus.DAL.Migrations;

/// <summary>Пересчитывает поправки тем по сохраненным оценкам при изменении шага.</summary>
[DbContext(typeof(DayInFocusDbContext))]
[Migration("20261229180000_SmoothNewsFeedbackWeights")]
public sealed class SmoothNewsFeedbackWeights : Migration
{
    /// <inheritdoc/>
    protected override void Up(MigrationBuilder migrationBuilder) =>
        Recalculate(
            migrationBuilder,
            "0.02"
        );

    /// <inheritdoc/>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        Recalculate(
            migrationBuilder,
            "0.10"
        );

    /// <summary>Обновляет только веса интересов, для которых хранятся оценки.</summary>
    /// <param name="migrationBuilder">Построитель операций миграции.</param>
    /// <param name="step">Фиксированный числовой литерал шага для SQL.</param>
    private static void Recalculate(
        MigrationBuilder migrationBuilder,
        string step) =>
        migrationBuilder.Sql($$"""
            WITH totals AS (
                SELECT feedback."UserId", source."NewsTopicId",
                       SUM(CASE WHEN feedback."IsInteresting" THEN 1 ELSE -1 END) AS balance
                FROM "NewsFeedback" AS feedback
                JOIN "NewsArticles" AS article ON article."Id" = feedback."NewsArticleId"
                JOIN "NewsSources" AS source ON source."Id" = article."NewsSourceId"
                GROUP BY feedback."UserId", source."NewsTopicId"
            )
            UPDATE "UserInterests" AS interest
            SET "Weight" = GREATEST(-0.50, LEAST(0.50, totals.balance * {{step}}))
            FROM totals
            WHERE interest."UserId" = totals."UserId"
              AND interest."NewsTopicId" = totals."NewsTopicId";
            """);
}