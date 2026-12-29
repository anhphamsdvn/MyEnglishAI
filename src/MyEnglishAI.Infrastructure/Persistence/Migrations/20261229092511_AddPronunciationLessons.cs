using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEnglishAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPronunciationLessons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlphabetLetters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Letter = table.Column<string>(type: "TEXT", nullable: false),
                    NameIpa = table.Column<string>(type: "TEXT", nullable: false),
                    NameHintVi = table.Column<string>(type: "TEXT", nullable: false),
                    TipVi = table.Column<string>(type: "TEXT", nullable: false),
                    Sounds = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlphabetLetters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SpellingPatterns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Group = table.Column<int>(type: "INTEGER", nullable: false),
                    Pattern = table.Column<string>(type: "TEXT", nullable: false),
                    Ipa = table.Column<string>(type: "TEXT", nullable: false),
                    HintVi = table.Column<string>(type: "TEXT", nullable: false),
                    RuleVi = table.Column<string>(type: "TEXT", nullable: false),
                    Words = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpellingPatterns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WordFamilies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Root = table.Column<string>(type: "TEXT", nullable: false),
                    MeaningVi = table.Column<string>(type: "TEXT", nullable: false),
                    NoteVi = table.Column<string>(type: "TEXT", nullable: false),
                    Topic = table.Column<int>(type: "INTEGER", nullable: false),
                    Members = table.Column<string>(type: "TEXT", nullable: true),
                    Related = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordFamilies", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlphabetLetters_Letter",
                table: "AlphabetLetters",
                column: "Letter",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WordFamilies_Root",
                table: "WordFamilies",
                column: "Root",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlphabetLetters");

            migrationBuilder.DropTable(
                name: "SpellingPatterns");

            migrationBuilder.DropTable(
                name: "WordFamilies");
        }
    }
}
