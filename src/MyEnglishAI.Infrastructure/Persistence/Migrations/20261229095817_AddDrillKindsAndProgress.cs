using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEnglishAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDrillKindsAndProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompletedCount",
                table: "SpeakingDrills",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "GuideVi",
                table: "SpeakingDrills",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "SpeakingDrills",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "LastCompletedOn",
                table: "SpeakingDrills",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedCount",
                table: "SpeakingDrills");

            migrationBuilder.DropColumn(
                name: "GuideVi",
                table: "SpeakingDrills");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "SpeakingDrills");

            migrationBuilder.DropColumn(
                name: "LastCompletedOn",
                table: "SpeakingDrills");
        }
    }
}
