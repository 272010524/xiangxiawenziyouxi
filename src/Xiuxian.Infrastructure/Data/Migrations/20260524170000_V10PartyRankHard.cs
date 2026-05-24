using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524170000_V10PartyRankHard")]
public partial class V10PartyRankHard : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Parties",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                LeaderWxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                MembersJson = table.Column<string>(type: "TEXT", nullable: false),
                Purpose = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Parties", x => x.Id));

        migrationBuilder.AddColumn<long>(name: "PartyId", table: "Players", type: "INTEGER", nullable: true);
        migrationBuilder.AddColumn<int>(name: "Rank3v3Score", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1000);
        migrationBuilder.AddColumn<string>(name: "Rank3v3Json", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "HardDungeonJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<int>(name: "PendingHardDungeonId", table: "Players", type: "INTEGER", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Parties");
        migrationBuilder.DropColumn(name: "PartyId", table: "Players");
        migrationBuilder.DropColumn(name: "Rank3v3Score", table: "Players");
        migrationBuilder.DropColumn(name: "Rank3v3Json", table: "Players");
        migrationBuilder.DropColumn(name: "HardDungeonJson", table: "Players");
        migrationBuilder.DropColumn(name: "PendingHardDungeonId", table: "Players");
    }
}
