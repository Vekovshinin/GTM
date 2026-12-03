using System;
using GTM.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GTM.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261029143000_AddPlastReservesAndHistory")]
    public partial class AddPlastReservesAndHistory : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(name: "Area", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<string>(name: "FluidType", table: "Plasts", type: "text", nullable: false, defaultValue: "Oil");
            migrationBuilder.AddColumn<double>(name: "GasSaturation", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<double>(name: "InitialGasReserves", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<double>(name: "InitialOilReserves", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<double>(name: "OilSaturation", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<double>(name: "RemainingGasReserves", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<double>(name: "RemainingOilReserves", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);
            migrationBuilder.AddColumn<double>(name: "Thickness", table: "Plasts", type: "double precision", nullable: false, defaultValue: 0.0);

            migrationBuilder.CreateTable(
                name: "PlastMeasurements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PlastId = table.Column<string>(type: "text", nullable: false),
                    ReservoirPressure = table.Column<double>(type: "double precision", nullable: false),
                    Porosity = table.Column<double>(type: "double precision", nullable: false),
                    Permeability = table.Column<double>(type: "double precision", nullable: false),
                    RemainingOil = table.Column<double>(type: "double precision", nullable: false),
                    RemainingGas = table.Column<double>(type: "double precision", nullable: false),
                    CumulativeOil = table.Column<double>(type: "double precision", nullable: false),
                    CumulativeGas = table.Column<double>(type: "double precision", nullable: false),
                    RecoveryFactorOil = table.Column<double>(type: "double precision", nullable: false),
                    RecoveryFactorGas = table.Column<double>(type: "double precision", nullable: false),
                    DailyOilRate = table.Column<double>(type: "double precision", nullable: false),
                    DailyGasRate = table.Column<double>(type: "double precision", nullable: false),
                    WaterCut = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlastMeasurements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlastMeasurements_Plasts_PlastId",
                        column: x => x.PlastId,
                        principalTable: "Plasts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlastMeasurements_PlastId_Date",
                table: "PlastMeasurements",
                columns: new[] { "PlastId", "Date" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PlastMeasurements");
            migrationBuilder.DropColumn(name: "Area", table: "Plasts");
            migrationBuilder.DropColumn(name: "FluidType", table: "Plasts");
            migrationBuilder.DropColumn(name: "GasSaturation", table: "Plasts");
            migrationBuilder.DropColumn(name: "InitialGasReserves", table: "Plasts");
            migrationBuilder.DropColumn(name: "InitialOilReserves", table: "Plasts");
            migrationBuilder.DropColumn(name: "OilSaturation", table: "Plasts");
            migrationBuilder.DropColumn(name: "RemainingGasReserves", table: "Plasts");
            migrationBuilder.DropColumn(name: "RemainingOilReserves", table: "Plasts");
            migrationBuilder.DropColumn(name: "Thickness", table: "Plasts");
        }
    }
}
