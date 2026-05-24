using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524120000_V05PotentialNascentPvp")]
public partial class V05PotentialNascentPvp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "RedName", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "PotentialResets", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<string>(name: "NascentSoulJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "XianYuanJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "ExploreDailyDate", table: "Players", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<int>(name: "ExploreCountToday", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "RedName", table: "Players");
        migrationBuilder.DropColumn(name: "PotentialResets", table: "Players");
        migrationBuilder.DropColumn(name: "NascentSoulJson", table: "Players");
        migrationBuilder.DropColumn(name: "XianYuanJson", table: "Players");
        migrationBuilder.DropColumn(name: "ExploreDailyDate", table: "Players");
        migrationBuilder.DropColumn(name: "ExploreCountToday", table: "Players");
    }
}
