using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524190000_V13CaveSpiritVein")]
public partial class V13CaveSpiritVein : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "SpiritVeinJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");

        migrationBuilder.CreateTable(
            name: "SpiritVeinSlots",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                TierKey = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                SlotIndex = table.Column<int>(type: "INTEGER", nullable: false),
                HolderWxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                HolderPlayerId = table.Column<long>(type: "INTEGER", nullable: true),
                HolderNickName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_SpiritVeinSlots", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_SpiritVeinSlots_TierKey_SlotIndex",
            table: "SpiritVeinSlots",
            columns: new[] { "TierKey", "SlotIndex" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SpiritVeinSlots");
        migrationBuilder.DropColumn(name: "SpiritVeinJson", table: "Players");
    }
}
