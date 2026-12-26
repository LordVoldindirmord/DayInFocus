using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayInFocus.DAL.Migrations
{
    /// <inheritdoc/>
    public partial class UseOnboardingFlag : Migration
    {
        /// <inheritdoc/>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "AspNetUsers"
                    RENAME COLUMN "OnboardingCompletedAt" TO "IsOnboardingCompleted";

                ALTER TABLE "AspNetUsers"
                    ALTER COLUMN "IsOnboardingCompleted" TYPE boolean
                        USING ("IsOnboardingCompleted" IS NOT NULL),
                    ALTER COLUMN "IsOnboardingCompleted" SET NOT NULL,
                    ALTER COLUMN "IsOnboardingCompleted" SET DEFAULT FALSE;
                """);
        }

        /// <inheritdoc/>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Точная дата утрачена. Для пройденной настройки сохраняем признак непустого значения.
            migrationBuilder.Sql("""
                ALTER TABLE "AspNetUsers"
                    ALTER COLUMN "IsOnboardingCompleted" DROP DEFAULT,
                    ALTER COLUMN "IsOnboardingCompleted" DROP NOT NULL;

                ALTER TABLE "AspNetUsers"
                    ALTER COLUMN "IsOnboardingCompleted" TYPE timestamp with time zone
                        USING (CASE WHEN "IsOnboardingCompleted" THEN '-infinity'::timestamptz ELSE NULL END);

                ALTER TABLE "AspNetUsers"
                    RENAME COLUMN "IsOnboardingCompleted" TO "OnboardingCompletedAt";
                """);
        }
    }
}