using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NursingMarketplace.Business.Migrations
{
    /// <inheritdoc />
    public partial class Phase06_Subscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SubscriptionPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    DurationDays = table.Column<int>(type: "integer", nullable: true),
                    OfferQuota = table.Column<int>(type: "integer", nullable: true),
                    IsUnlimited = table.Column<bool>(type: "boolean", nullable: false),
                    QuotaPeriod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsFree = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NurseSubscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NurseProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<int>(type: "integer", nullable: false),
                    PlanName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    OfferQuota = table.Column<int>(type: "integer", nullable: true),
                    IsUnlimited = table.Column<bool>(type: "boolean", nullable: false),
                    QuotaPeriod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    GrantedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NurseSubscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NurseSubscriptions_NurseProfiles_NurseProfileId",
                        column: x => x.NurseProfileId,
                        principalTable: "NurseProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NurseSubscriptions_SubscriptionPlans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "SubscriptionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NurseSubscriptions_Users_GrantedByUserId",
                        column: x => x.GrantedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "OfferUsage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NurseSubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    NurseProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodKey = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfferUsage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OfferUsage_NurseProfiles_NurseProfileId",
                        column: x => x.NurseProfileId,
                        principalTable: "NurseProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OfferUsage_NurseSubscriptions_NurseSubscriptionId",
                        column: x => x.NurseSubscriptionId,
                        principalTable: "NurseSubscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NurseSubscriptions_GrantedByUserId",
                table: "NurseSubscriptions",
                column: "GrantedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_NurseSubscriptions_NurseProfileId_StartsAt",
                table: "NurseSubscriptions",
                columns: new[] { "NurseProfileId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseSubscriptions_NurseProfileId_Status",
                table: "NurseSubscriptions",
                columns: new[] { "NurseProfileId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_NurseSubscriptions_PlanId",
                table: "NurseSubscriptions",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_OfferUsage_NurseProfileId_PeriodKey",
                table: "OfferUsage",
                columns: new[] { "NurseProfileId", "PeriodKey" });

            migrationBuilder.CreateIndex(
                name: "IX_OfferUsage_NurseSubscriptionId",
                table: "OfferUsage",
                column: "NurseSubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_OfferUsage_OfferId",
                table: "OfferUsage",
                column: "OfferId");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlans_IsActive",
                table: "SubscriptionPlans",
                column: "IsActive");

            migrationBuilder.Sql("""
                INSERT INTO "SubscriptionPlans"
                    ("Name", "Price", "DurationDays", "OfferQuota",
                     "IsUnlimited", "QuotaPeriod", "IsFree", "IsActive",
                     "CreatedAt")
                SELECT 'Free', 0, NULL, 2, FALSE, 'Daily', TRUE, TRUE,
                       CURRENT_TIMESTAMP
                WHERE NOT EXISTS (
                    SELECT 1 FROM "SubscriptionPlans" WHERE "Name" = 'Free');

                INSERT INTO "SubscriptionPlans"
                    ("Name", "Price", "DurationDays", "OfferQuota",
                     "IsUnlimited", "QuotaPeriod", "IsFree", "IsActive",
                     "CreatedAt")
                SELECT 'Monthly', 199, 30, 5, FALSE, 'PerSubscription', FALSE,
                       TRUE, CURRENT_TIMESTAMP
                WHERE NOT EXISTS (
                    SELECT 1 FROM "SubscriptionPlans" WHERE "Name" = 'Monthly');

                INSERT INTO "SubscriptionPlans"
                    ("Name", "Price", "DurationDays", "OfferQuota",
                     "IsUnlimited", "QuotaPeriod", "IsFree", "IsActive",
                     "CreatedAt")
                SELECT 'Yearly', 1499, 365, NULL, TRUE, 'PerSubscription',
                       FALSE, TRUE, CURRENT_TIMESTAMP
                WHERE NOT EXISTS (
                    SELECT 1 FROM "SubscriptionPlans" WHERE "Name" = 'Yearly');
                """);

            migrationBuilder.Sql("""
                INSERT INTO "NurseSubscriptions"
                    ("Id", "NurseProfileId", "PlanId", "PlanName", "Price",
                     "OfferQuota", "IsUnlimited", "QuotaPeriod", "StartsAt",
                     "EndsAt", "Status", "GrantedByUserId", "CreatedAt")
                SELECT gen_random_uuid(), n."Id", p."Id", p."Name", p."Price",
                       p."OfferQuota", p."IsUnlimited", p."QuotaPeriod",
                       CURRENT_TIMESTAMP, NULL, 'Active', NULL, CURRENT_TIMESTAMP
                FROM "NurseProfiles" n
                CROSS JOIN (
                    SELECT "Id", "Name", "Price", "OfferQuota", "IsUnlimited",
                           "QuotaPeriod"
                    FROM "SubscriptionPlans"
                    WHERE "IsFree" = TRUE
                    ORDER BY "Id"
                    LIMIT 1) p
                WHERE n."Status" = 'Approved'
                  AND NOT EXISTS (
                    SELECT 1 FROM "NurseSubscriptions" s
                    WHERE s."NurseProfileId" = n."Id"
                      AND s."Status" = 'Active');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OfferUsage");

            migrationBuilder.DropTable(
                name: "NurseSubscriptions");

            migrationBuilder.DropTable(
                name: "SubscriptionPlans");
        }
    }
}
