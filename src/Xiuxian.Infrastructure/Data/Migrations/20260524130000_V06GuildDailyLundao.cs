using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524130000_V06GuildDailyLundao")]
public partial class V06GuildDailyLundao : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Guilds",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                Level = table.Column<int>(type: "INTEGER", nullable: false),
                Merit = table.Column<long>(type: "INTEGER", nullable: false),
                LeaderWxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Guilds", x => x.Id));

        migrationBuilder.CreateIndex(name: "IX_Guilds_Name", table: "Guilds", column: "Name", unique: true);

        migrationBuilder.AddColumn<long>(name: "GuildId", table: "Players", type: "INTEGER", nullable: true);
        migrationBuilder.AddColumn<string>(name: "GuildRole", table: "Players", type: "TEXT", maxLength: 32, nullable: true);
        migrationBuilder.AddColumn<int>(name: "GuildContribution", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<string>(name: "DailyJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "LundaoJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<int>(name: "LundaoScore", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Guilds");
        migrationBuilder.DropColumn(name: "GuildId", table: "Players");
        migrationBuilder.DropColumn(name: "GuildRole", table: "Players");
        migrationBuilder.DropColumn(name: "GuildContribution", table: "Players");
        migrationBuilder.DropColumn(name: "DailyJson", table: "Players");
        migrationBuilder.DropColumn(name: "LundaoJson", table: "Players");
        migrationBuilder.DropColumn(name: "LundaoScore", table: "Players");
    }
}
