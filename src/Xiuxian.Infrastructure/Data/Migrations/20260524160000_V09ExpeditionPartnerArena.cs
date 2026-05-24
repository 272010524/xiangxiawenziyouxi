using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524160000_V09ExpeditionPartnerArena")]
public partial class V09ExpeditionPartnerArena : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "PartnerWxId", table: "Players", type: "TEXT", maxLength: 128, nullable: true);
        migrationBuilder.AddColumn<int>(name: "PartnerBondLevel", table: "Players", type: "INTEGER", nullable: false, defaultValue: 1);
        migrationBuilder.AddColumn<int>(name: "PartnerBondExp", table: "Players", type: "INTEGER", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<string>(name: "PartnerSinceDate", table: "Players", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<string>(name: "PendingPartnerFromWxId", table: "Players", type: "TEXT", maxLength: 128, nullable: true);
        migrationBuilder.AddColumn<string>(name: "ExpeditionJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<bool>(name: "InArena", table: "Players", type: "INTEGER", nullable: false, defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PartnerWxId", table: "Players");
        migrationBuilder.DropColumn(name: "PartnerBondLevel", table: "Players");
        migrationBuilder.DropColumn(name: "PartnerBondExp", table: "Players");
        migrationBuilder.DropColumn(name: "PartnerSinceDate", table: "Players");
        migrationBuilder.DropColumn(name: "PendingPartnerFromWxId", table: "Players");
        migrationBuilder.DropColumn(name: "ExpeditionJson", table: "Players");
        migrationBuilder.DropColumn(name: "InArena", table: "Players");
    }
}
