using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524180000_V11HeartExpeditionSkill")]
public partial class V11HeartExpeditionSkill : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(name: "Insight", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0L);
        migrationBuilder.AddColumn<string>(name: "HeartMethodsJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Insight", table: "Players");
        migrationBuilder.DropColumn(name: "HeartMethodsJson", table: "Players");
    }
}
