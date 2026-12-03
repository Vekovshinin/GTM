using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GTM.Migrations
{
    /// <inheritdoc />
    public partial class AddEngineeringProductMinimum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "CalendarDays",
                table: "Wells",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "DowntimeDays",
                table: "Wells",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "FundStatus",
                table: "Wells",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AreaSource",
                table: "Plasts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PermeabilitySource",
                table: "Plasts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PorositySource",
                table: "Plasts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PressureSource",
                table: "Plasts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReservesSource",
                table: "Plasts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ThicknessSource",
                table: "Plasts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "StoragePath",
                table: "ModelFiles",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QualityFlags",
                table: "Measurements",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ArchivePath",
                table: "GtmModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "GtmModels",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "GtmModels",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ConstructorJobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "ConstructorJobs",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AnalysisRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    JobId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Target = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    WellId = table.Column<string>(type: "text", nullable: true),
                    PlastId = table.Column<string>(type: "text", nullable: true),
                    Parameter = table.Column<string>(type: "text", nullable: true),
                    PeriodFrom = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PeriodTo = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    HorizonDays = table.Column<int>(type: "integer", nullable: true),
                    ParametersJson = table.Column<string>(type: "text", nullable: false),
                    ResultJson = table.Column<string>(type: "text", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalysisRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnalysisRuns_ConstructorJobs_JobId",
                        column: x => x.JobId,
                        principalTable: "ConstructorJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Login = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GtmInterventions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ModelId = table.Column<int>(type: "integer", nullable: false),
                    JobId = table.Column<int>(type: "integer", nullable: true),
                    WellId = table.Column<string>(type: "text", nullable: true),
                    PlastId = table.Column<string>(type: "text", nullable: true),
                    Type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PlannedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpectedOilGain = table.Column<double>(type: "double precision", nullable: false),
                    ActualOilGain = table.Column<double>(type: "double precision", nullable: true),
                    EffectDecayDays = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GtmInterventions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GtmInterventions_ConstructorJobs_JobId",
                        column: x => x.JobId,
                        principalTable: "ConstructorJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_GtmInterventions_GtmModels_ModelId",
                        column: x => x.ModelId,
                        principalTable: "GtmModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PvtProperties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ModelId = table.Column<int>(type: "integer", nullable: false),
                    OilDensity = table.Column<double>(type: "double precision", nullable: false),
                    GasDensity = table.Column<double>(type: "double precision", nullable: false),
                    Bo = table.Column<double>(type: "double precision", nullable: false),
                    Bg = table.Column<double>(type: "double precision", nullable: false),
                    Rs = table.Column<double>(type: "double precision", nullable: false),
                    SourceFile = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PvtProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PvtProperties_GtmModels_ModelId",
                        column: x => x.ModelId,
                        principalTable: "GtmModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnalysisRuns_JobId",
                table: "AnalysisRuns",
                column: "JobId");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Login",
                table: "AppUsers",
                column: "Login",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GtmInterventions_JobId",
                table: "GtmInterventions",
                column: "JobId");

            migrationBuilder.CreateIndex(
                name: "IX_GtmInterventions_ModelId",
                table: "GtmInterventions",
                column: "ModelId");

            migrationBuilder.CreateIndex(
                name: "IX_PvtProperties_ModelId",
                table: "PvtProperties",
                column: "ModelId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalysisRuns");

            migrationBuilder.DropTable(
                name: "AppUsers");

            migrationBuilder.DropTable(
                name: "GtmInterventions");

            migrationBuilder.DropTable(
                name: "PvtProperties");

            migrationBuilder.DropColumn(
                name: "CalendarDays",
                table: "Wells");

            migrationBuilder.DropColumn(
                name: "DowntimeDays",
                table: "Wells");

            migrationBuilder.DropColumn(
                name: "FundStatus",
                table: "Wells");

            migrationBuilder.DropColumn(
                name: "AreaSource",
                table: "Plasts");

            migrationBuilder.DropColumn(
                name: "PermeabilitySource",
                table: "Plasts");

            migrationBuilder.DropColumn(
                name: "PorositySource",
                table: "Plasts");

            migrationBuilder.DropColumn(
                name: "PressureSource",
                table: "Plasts");

            migrationBuilder.DropColumn(
                name: "ReservesSource",
                table: "Plasts");

            migrationBuilder.DropColumn(
                name: "ThicknessSource",
                table: "Plasts");

            migrationBuilder.DropColumn(
                name: "StoragePath",
                table: "ModelFiles");

            migrationBuilder.DropColumn(
                name: "QualityFlags",
                table: "Measurements");

            migrationBuilder.DropColumn(
                name: "ArchivePath",
                table: "GtmModels");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "GtmModels");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "GtmModels");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ConstructorJobs");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "ConstructorJobs");
        }
    }
}
