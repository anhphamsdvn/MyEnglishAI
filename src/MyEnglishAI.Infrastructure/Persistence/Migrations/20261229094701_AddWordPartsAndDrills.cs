using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEnglishAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWordPartsAndDrills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SpeakingDrills",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    FocusVi = table.Column<string>(type: "TEXT", nullable: false),
                    Sentences = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpeakingDrills", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WordParts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Part = table.Column<string>(type: "TEXT", nullable: false),
                    Kind = table.Column<int>(type: "INTEGER", nullable: false),
                    MeaningVi = table.Column<string>(type: "TEXT", nullable: false),
                    NoteVi = table.Column<string>(type: "TEXT", nullable: false),
                    Topic = table.Column<int>(type: "INTEGER", nullable: false),
                    Words = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordParts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WordParts_Part",
                table: "WordParts",
                column: "Part",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SpeakingDrills");

            migrationBuilder.DropTable(
                name: "WordParts");
        }
    }
}
