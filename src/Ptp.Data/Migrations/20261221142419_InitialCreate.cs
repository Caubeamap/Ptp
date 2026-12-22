using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ptp.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "COUNTRY",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "char(2)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_COUNTRY", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CURRENCY",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "char(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CURRENCY", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PLACE",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CountryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLACE", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PLACE_COUNTRY_CountryId",
                        column: x => x.CountryId,
                        principalTable: "COUNTRY",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "JOURNEY",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CountryId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DurationDay = table.Column<int>(type: "int", nullable: true),
                    DurationNight = table.Column<int>(type: "int", nullable: true),
                    CurrencyId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JOURNEY", x => x.Id);
                    table.CheckConstraint("CK_JOURNEY_Status", "[Status] IN ('Planning', 'InProgress', 'Finished')");
                    table.ForeignKey(
                        name: "FK_JOURNEY_COUNTRY_CountryId",
                        column: x => x.CountryId,
                        principalTable: "COUNTRY",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_JOURNEY_CURRENCY_CurrencyId",
                        column: x => x.CurrencyId,
                        principalTable: "CURRENCY",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "JOURNEY_PLACE",
                columns: table => new
                {
                    JourneyId = table.Column<int>(type: "int", nullable: false),
                    PlaceId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JOURNEY_PLACE", x => new { x.JourneyId, x.PlaceId });
                    table.ForeignKey(
                        name: "FK_JOURNEY_PLACE_JOURNEY_JourneyId",
                        column: x => x.JourneyId,
                        principalTable: "JOURNEY",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JOURNEY_PLACE_PLACE_PlaceId",
                        column: x => x.PlaceId,
                        principalTable: "PLACE",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_COUNTRY_Code",
                table: "COUNTRY",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CURRENCY_Code",
                table: "CURRENCY",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JOURNEY_CountryId",
                table: "JOURNEY",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_JOURNEY_CurrencyId",
                table: "JOURNEY",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_JOURNEY_StartDate_Id",
                table: "JOURNEY",
                columns: new[] { "StartDate", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_JOURNEY_PLACE_PlaceId",
                table: "JOURNEY_PLACE",
                column: "PlaceId");

            migrationBuilder.CreateIndex(
                name: "IX_PLACE_CountryId",
                table: "PLACE",
                column: "CountryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JOURNEY_PLACE");

            migrationBuilder.DropTable(
                name: "JOURNEY");

            migrationBuilder.DropTable(
                name: "PLACE");

            migrationBuilder.DropTable(
                name: "CURRENCY");

            migrationBuilder.DropTable(
                name: "COUNTRY");
        }
    }
}
