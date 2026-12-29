using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEnglishAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSeedBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SeedBatches",
                columns: table => new
                {
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeedBatches", x => x.Name);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SeedBatches");
        }
    }
}
