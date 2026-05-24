using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524100000_LifeSkills")]
public partial class LifeSkills : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "MineLevel", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "MineExp", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "HerbLevel", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "HerbExp", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "ForgeLevel", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "ForgeExp", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "AlchemyLevel", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "AlchemyExp", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<int>(name: "Energy", table: "Players", type: "INTEGER", nullable: false, defaultValue: 100);
        migrationBuilder.AddColumn<int>(name: "CurrentMineAreaId", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "CurrentHerbAreaId", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<string>(name: "InventoryJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "PillDailyJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "EquippedWeaponJson", table: "Players", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<string>(name: "EquippedArmorJson", table: "Players", type: "TEXT", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "MineLevel", table: "Players");
        migrationBuilder.DropColumn(name: "MineExp", table: "Players");
        migrationBuilder.DropColumn(name: "HerbLevel", table: "Players");
        migrationBuilder.DropColumn(name: "HerbExp", table: "Players");
        migrationBuilder.DropColumn(name: "ForgeLevel", table: "Players");
        migrationBuilder.DropColumn(name: "ForgeExp", table: "Players");
        migrationBuilder.DropColumn(name: "AlchemyLevel", table: "Players");
        migrationBuilder.DropColumn(name: "AlchemyExp", table: "Players");
        migrationBuilder.DropColumn(name: "Energy", table: "Players");
        migrationBuilder.DropColumn(name: "CurrentMineAreaId", table: "Players");
        migrationBuilder.DropColumn(name: "CurrentHerbAreaId", table: "Players");
        migrationBuilder.DropColumn(name: "InventoryJson", table: "Players");
        migrationBuilder.DropColumn(name: "PillDailyJson", table: "Players");
        migrationBuilder.DropColumn(name: "EquippedWeaponJson", table: "Players");
        migrationBuilder.DropColumn(name: "EquippedArmorJson", table: "Players");
    }
}
