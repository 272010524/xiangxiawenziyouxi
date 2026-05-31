using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260531130000_V15Battlefield")]
public partial class V15Battlefield : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "BattlefieldRankId", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "BattlefieldStage", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "BattlefieldStars", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "BattlefieldMerit", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "SeasonBattlefieldMerit", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<string>(name: "BattlefieldJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "BattlefieldJson", table: "Players");
        migrationBuilder.DropColumn(name: "SeasonBattlefieldMerit", table: "Players");
        migrationBuilder.DropColumn(name: "BattlefieldMerit", table: "Players");
        migrationBuilder.DropColumn(name: "BattlefieldStars", table: "Players");
        migrationBuilder.DropColumn(name: "BattlefieldStage", table: "Players");
        migrationBuilder.DropColumn(name: "BattlefieldRankId", table: "Players");
    }
}
