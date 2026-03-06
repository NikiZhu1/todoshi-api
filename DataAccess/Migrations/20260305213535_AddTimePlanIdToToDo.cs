using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddTimePlanIdToToDo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimePlanId",
                table: "ToDos",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO "TimePlans" ("UserId", "Name")
                SELECT DISTINCT t."UserId", 'Default plan'
                FROM "ToDos" t
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM "TimePlans" tp
                    WHERE tp."UserId" = t."UserId"
                );
                """);

            migrationBuilder.Sql("""
                UPDATE "ToDos" t
                SET "TimePlanId" = tp."Id"
                FROM "TimePlans" tp
                WHERE t."UserId" = tp."UserId"
                  AND t."TimePlanId" IS NULL;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "TimePlanId",
                table: "ToDos",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ToDos_TimePlanId",
                table: "ToDos",
                column: "TimePlanId");

            migrationBuilder.AddForeignKey(
                name: "FK_ToDos_TimePlans_TimePlanId",
                table: "ToDos",
                column: "TimePlanId",
                principalTable: "TimePlans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ToDos_TimePlans_TimePlanId",
                table: "ToDos");

            migrationBuilder.DropIndex(
                name: "IX_ToDos_TimePlanId",
                table: "ToDos");

            migrationBuilder.DropColumn(
                name: "TimePlanId",
                table: "ToDos");
        }
    }
}
