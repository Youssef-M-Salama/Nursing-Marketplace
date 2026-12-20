using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NursingMarketplace.Business.Migrations
{
    /// <inheritdoc />
    public partial class Phase07_Offers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OfferUsage_OfferId",
                table: "OfferUsage");

            migrationBuilder.CreateTable(
                name: "Offers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CareRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    NurseProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PricingUnit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AvailabilityNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Intro = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Offers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Offers_CareRequests_CareRequestId",
                        column: x => x.CareRequestId,
                        principalTable: "CareRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Offers_NurseProfiles_NurseProfileId",
                        column: x => x.NurseProfileId,
                        principalTable: "NurseProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OfferUsage_OfferId",
                table: "OfferUsage",
                column: "OfferId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Offers_CareRequestId_NurseProfileId",
                table: "Offers",
                columns: new[] { "CareRequestId", "NurseProfileId" },
                unique: true,
                filter: "\"Status\" = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_Offers_CareRequestId_Status",
                table: "Offers",
                columns: new[] { "CareRequestId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Offers_NurseProfileId_Status",
                table: "Offers",
                columns: new[] { "NurseProfileId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_OfferUsage_Offers_OfferId",
                table: "OfferUsage",
                column: "OfferId",
                principalTable: "Offers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OfferUsage_Offers_OfferId",
                table: "OfferUsage");

            migrationBuilder.DropTable(
                name: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_OfferUsage_OfferId",
                table: "OfferUsage");

            migrationBuilder.CreateIndex(
                name: "IX_OfferUsage_OfferId",
                table: "OfferUsage",
                column: "OfferId");
        }
    }
}
