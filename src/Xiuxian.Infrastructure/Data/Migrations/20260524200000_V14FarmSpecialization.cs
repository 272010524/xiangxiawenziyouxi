using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524200000_V14FarmSpecialization")]
public partial class V14FarmSpecialization : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "FarmLevel", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<string>(name: "FarmJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
        migrationBuilder.AddColumn<string>(name: "SpecializationKey", table: "Players", type: "TEXT", maxLength: 32, nullable: true);
        migrationBuilder.AddColumn<string>(name: "SkillsJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "FarmLevel", table: "Players");
        migrationBuilder.DropColumn(name: "FarmJson", table: "Players");
        migrationBuilder.DropColumn(name: "SpecializationKey", table: "Players");
        migrationBuilder.DropColumn(name: "SkillsJson", table: "Players");
    }
}
