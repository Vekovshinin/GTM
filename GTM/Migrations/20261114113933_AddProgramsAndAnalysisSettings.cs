using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GTM.Migrations
{
    /// <inheritdoc />
    public partial class AddProgramsAndAnalysisSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ProgramId",
                table: "GtmInterventions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AnalysisSettingsJson",
                table: "ConstructorJobs",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InterventionPrograms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ModelId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Comment = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterventionPrograms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterventionPrograms_GtmModels_ModelId",
                        column: x => x.ModelId,
                        principalTable: "GtmModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GtmInterventions_ProgramId",
                table: "GtmInterventions",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_InterventionPrograms_ModelId",
                table: "InterventionPrograms",
                column: "ModelId");

            migrationBuilder.AddForeignKey(
                name: "FK_GtmInterventions_InterventionPrograms_ProgramId",
                table: "GtmInterventions",
                column: "ProgramId",
                principalTable: "InterventionPrograms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GtmInterventions_InterventionPrograms_ProgramId",
                table: "GtmInterventions");

            migrationBuilder.DropTable(
                name: "InterventionPrograms");

            migrationBuilder.DropIndex(
                name: "IX_GtmInterventions_ProgramId",
                table: "GtmInterventions");

            migrationBuilder.DropColumn(
                name: "ProgramId",
                table: "GtmInterventions");

            migrationBuilder.DropColumn(
                name: "AnalysisSettingsJson",
                table: "ConstructorJobs");
        }
    }
}
