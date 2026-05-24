using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524240000_V18CooldownsXianqiSocial")]
public partial class V18CooldownsXianqiSocial : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "CooldownsJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "XianqiJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "NobilityKey", table: "Players", type: "TEXT", maxLength: 32, nullable: true);
        migrationBuilder.AddColumn<string>(name: "SpouseWxId", table: "Players", type: "TEXT", maxLength: 128, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CooldownsJson", table: "Players");
        migrationBuilder.DropColumn(name: "XianqiJson", table: "Players");
        migrationBuilder.DropColumn(name: "NobilityKey", table: "Players");
        migrationBuilder.DropColumn(name: "SpouseWxId", table: "Players");
    }
}
