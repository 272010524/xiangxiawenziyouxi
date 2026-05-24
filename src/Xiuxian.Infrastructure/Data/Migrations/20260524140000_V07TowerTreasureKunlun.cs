using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524140000_V07TowerTreasureKunlun")]
public partial class V07TowerTreasureKunlun : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "TowerFloor", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "TowerSweepToday", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<string>(name: "TowerDailyDate", table: "Players", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<string>(name: "TreasuresJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<int>(name: "KunlunFeathers", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "TowerFloor", table: "Players");
        migrationBuilder.DropColumn(name: "TowerSweepToday", table: "Players");
        migrationBuilder.DropColumn(name: "TowerDailyDate", table: "Players");
        migrationBuilder.DropColumn(name: "TreasuresJson", table: "Players");
        migrationBuilder.DropColumn(name: "KunlunFeathers", table: "Players");
    }
}
