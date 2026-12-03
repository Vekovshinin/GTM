using GTM.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GTM.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261030100000_BindWellsAndPlastsToModel")]
    public partial class BindWellsAndPlastsToModel : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "ModelId", table: "Wells", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(name: "ModelId", table: "Plasts", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(name: "ModelId", table: "Measurements", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(name: "ModelId", table: "PlastMeasurements", type: "integer", nullable: false, defaultValue: 0);

            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    oldest int;
                    newest int;
                    model_count int;
                BEGIN
                    SELECT COUNT(*), MIN("Id"), MAX("Id") INTO model_count, oldest, newest FROM "GtmModels";
                    IF oldest IS NULL THEN
                        RETURN;
                    END IF;

                    UPDATE "Wells" SET "ModelId" = oldest WHERE "ModelId" = 0;
                    UPDATE "Plasts" SET "ModelId" = oldest WHERE "ModelId" = 0;

                    IF newest IS DISTINCT FROM oldest THEN
                        -- Только явные объекты тестового архива «Северный Увал».
                        -- Нельзя использовать LIKE 'W_3%', иначе W_3 (скв. 103) уезжает из VIN.
                        UPDATE "Wells"
                        SET "ModelId" = newest
                        WHERE "Id" IN (
                            'UKPG_SU', 'INJ_41', 'INJ_42',
                            'W_301', 'W_302', 'W_303', 'W_304', 'W_305', 'W_306',
                            'W_307', 'W_308', 'W_309', 'W_310', 'W_311', 'W_312'
                        )
                           OR "Name" ILIKE '%северный увал%';

                        UPDATE "Plasts"
                        SET "ModelId" = newest
                        WHERE "Id" IN ('L_A', 'L_B', 'L_C')
                           OR "Name" IN ('Юра-А', 'Мел-Б', 'Сеноман-С');
                    END IF;

                    UPDATE "Measurements" AS m
                    SET "ModelId" = w."ModelId"
                    FROM "Wells" AS w
                    WHERE m."WellId" = w."Id";

                    UPDATE "PlastMeasurements" AS p
                    SET "ModelId" = l."ModelId"
                    FROM "Plasts" AS l
                    WHERE p."PlastId" = l."Id";

                    UPDATE "Wells" SET "PlastId" = NULL WHERE "PlastId" = '';
                    UPDATE "Wells" AS w
                    SET "PlastId" = NULL
                    WHERE w."PlastId" IS NOT NULL
                      AND NOT EXISTS (
                          SELECT 1 FROM "Plasts" AS l
                          WHERE l."Id" = w."PlastId" AND l."ModelId" = w."ModelId"
                      );

                    DELETE FROM "PlastMeasurements" AS p
                    WHERE NOT EXISTS (
                        SELECT 1 FROM "Plasts" AS l
                        WHERE l."Id" = p."PlastId" AND l."ModelId" = p."ModelId"
                    );
                END $$;
                """);

            migrationBuilder.DropForeignKey(name: "FK_Measurements_Wells_WellId", table: "Measurements");
            migrationBuilder.DropForeignKey(name: "FK_Wells_Plasts_PlastId", table: "Wells");
            migrationBuilder.DropForeignKey(name: "FK_PlastMeasurements_Plasts_PlastId", table: "PlastMeasurements");

            migrationBuilder.DropPrimaryKey(name: "PK_Wells", table: "Wells");
            migrationBuilder.DropPrimaryKey(name: "PK_Plasts", table: "Plasts");
            migrationBuilder.DropIndex(name: "IX_Wells_PlastId", table: "Wells");
            migrationBuilder.DropIndex(name: "IX_Measurements_WellId", table: "Measurements");
            migrationBuilder.DropIndex(name: "IX_PlastMeasurements_PlastId_Date", table: "PlastMeasurements");

            migrationBuilder.AddPrimaryKey(name: "PK_Wells", table: "Wells", columns: new[] { "ModelId", "Id" });
            migrationBuilder.AddPrimaryKey(name: "PK_Plasts", table: "Plasts", columns: new[] { "ModelId", "Id" });

            migrationBuilder.CreateIndex(name: "IX_Wells_ModelId_PlastId", table: "Wells", columns: new[] { "ModelId", "PlastId" });
            migrationBuilder.CreateIndex(name: "IX_Measurements_ModelId_WellId_Date", table: "Measurements", columns: new[] { "ModelId", "WellId", "Date" });
            migrationBuilder.CreateIndex(name: "IX_PlastMeasurements_ModelId_PlastId_Date", table: "PlastMeasurements", columns: new[] { "ModelId", "PlastId", "Date" });

            migrationBuilder.AddForeignKey(
                name: "FK_Wells_GtmModels_ModelId",
                table: "Wells",
                column: "ModelId",
                principalTable: "GtmModels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Plasts_GtmModels_ModelId",
                table: "Plasts",
                column: "ModelId",
                principalTable: "GtmModels",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Wells_Plasts_ModelId_PlastId",
                table: "Wells",
                columns: new[] { "ModelId", "PlastId" },
                principalTable: "Plasts",
                principalColumns: new[] { "ModelId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Measurements_Wells_ModelId_WellId",
                table: "Measurements",
                columns: new[] { "ModelId", "WellId" },
                principalTable: "Wells",
                principalColumns: new[] { "ModelId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PlastMeasurements_Plasts_ModelId_PlastId",
                table: "PlastMeasurements",
                columns: new[] { "ModelId", "PlastId" },
                principalTable: "Plasts",
                principalColumns: new[] { "ModelId", "Id" },
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Measurements_Wells_ModelId_WellId", table: "Measurements");
            migrationBuilder.DropForeignKey(name: "FK_PlastMeasurements_Plasts_ModelId_PlastId", table: "PlastMeasurements");
            migrationBuilder.DropForeignKey(name: "FK_Wells_Plasts_ModelId_PlastId", table: "Wells");
            migrationBuilder.DropForeignKey(name: "FK_Wells_GtmModels_ModelId", table: "Wells");
            migrationBuilder.DropForeignKey(name: "FK_Plasts_GtmModels_ModelId", table: "Plasts");

            migrationBuilder.DropPrimaryKey(name: "PK_Wells", table: "Wells");
            migrationBuilder.DropPrimaryKey(name: "PK_Plasts", table: "Plasts");
            migrationBuilder.DropIndex(name: "IX_Wells_ModelId_PlastId", table: "Wells");
            migrationBuilder.DropIndex(name: "IX_Measurements_ModelId_WellId_Date", table: "Measurements");
            migrationBuilder.DropIndex(name: "IX_PlastMeasurements_ModelId_PlastId_Date", table: "PlastMeasurements");

            migrationBuilder.DropColumn(name: "ModelId", table: "Wells");
            migrationBuilder.DropColumn(name: "ModelId", table: "Plasts");
            migrationBuilder.DropColumn(name: "ModelId", table: "Measurements");
            migrationBuilder.DropColumn(name: "ModelId", table: "PlastMeasurements");

            migrationBuilder.AddPrimaryKey(name: "PK_Wells", table: "Wells", column: "Id");
            migrationBuilder.AddPrimaryKey(name: "PK_Plasts", table: "Plasts", column: "Id");
            migrationBuilder.CreateIndex(name: "IX_Wells_PlastId", table: "Wells", column: "PlastId");
            migrationBuilder.CreateIndex(name: "IX_Measurements_WellId", table: "Measurements", column: "WellId");
            migrationBuilder.CreateIndex(name: "IX_PlastMeasurements_PlastId_Date", table: "PlastMeasurements", columns: new[] { "PlastId", "Date" });

            migrationBuilder.AddForeignKey(
                name: "FK_Wells_Plasts_PlastId",
                table: "Wells",
                column: "PlastId",
                principalTable: "Plasts",
                principalColumn: "Id");
            migrationBuilder.AddForeignKey(
                name: "FK_Measurements_Wells_WellId",
                table: "Measurements",
                column: "WellId",
                principalTable: "Wells",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey(
                name: "FK_PlastMeasurements_Plasts_PlastId",
                table: "PlastMeasurements",
                column: "PlastId",
                principalTable: "Plasts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
