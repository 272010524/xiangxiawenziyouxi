using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524110000_DungeonRunRing")]
public partial class DungeonRunRing : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "DungeonRunsToday", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<string>(name: "DungeonDailyDate", table: "Players", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<int>(name: "PendingDungeonId", table: "Players", type: "INTEGER", nullable: true);
        migrationBuilder.AddColumn<string>(name: "RunRingJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "DungeonRunsToday", table: "Players");
        migrationBuilder.DropColumn(name: "DungeonDailyDate", table: "Players");
        migrationBuilder.DropColumn(name: "PendingDungeonId", table: "Players");
        migrationBuilder.DropColumn(name: "RunRingJson", table: "Players");
    }
}
