using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NursingMarketplace.Business.Migrations
{
    /// <inheritdoc />
    public partial class Phase01_Reliability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldDefaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.Sql(
                """
                ALTER TABLE "OtpCodes"
                ALTER COLUMN "Purpose" TYPE character varying(30)
                USING CASE "Purpose"
                    WHEN 1 THEN 'VerifyPhone'
                    WHEN 2 THEN 'VerifyEmail'
                    WHEN 3 THEN 'ResetPassword'
                    ELSE "Purpose"::text
                END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE "AuditLogs"
                ALTER COLUMN "Details" TYPE text
                USING "Details"::text;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityType_EntityId",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_EntityType_EntityId",
                table: "AuditLogs");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true,
                defaultValueSql: "CURRENT_TIMESTAMP",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.Sql(
                """
                ALTER TABLE "OtpCodes"
                ALTER COLUMN "Purpose" TYPE integer
                USING CASE "Purpose"
                    WHEN 'VerifyPhone' THEN 1
                    WHEN 'VerifyEmail' THEN 2
                    WHEN 'ResetPassword' THEN 3
                    ELSE 0
                END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE "AuditLogs"
                ALTER COLUMN "Details" TYPE jsonb
                USING "Details"::jsonb;
                """);
        }
    }
}
