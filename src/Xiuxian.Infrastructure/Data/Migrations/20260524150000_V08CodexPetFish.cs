using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524150000_V08CodexPetFish")]
public partial class V08CodexPetFish : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "MaxMapUnlocked", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<string>(name: "CodexJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "PetsJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "FishingDailyDate", table: "Players", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<int>(name: "FishingCountToday", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "MaxMapUnlocked", table: "Players");
        migrationBuilder.DropColumn(name: "CodexJson", table: "Players");
        migrationBuilder.DropColumn(name: "PetsJson", table: "Players");
        migrationBuilder.DropColumn(name: "FishingDailyDate", table: "Players");
        migrationBuilder.DropColumn(name: "FishingCountToday", table: "Players");
    }
}
