using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524000000_Initial")]
public partial class Initial : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MessageDedups",
            columns: table => new
            {
                MessageId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                ReceivedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_MessageDedups", x => x.MessageId));

        migrationBuilder.CreateTable(
            name: "Players",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                WxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                NickName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                Level = table.Column<int>(type: "INTEGER", nullable: false),
                RealmName = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                Cultivation = table.Column<long>(type: "INTEGER", nullable: false),
                SpiritStones = table.Column<long>(type: "INTEGER", nullable: false),
                SpiritCrystals = table.Column<long>(type: "INTEGER", nullable: false),
                BoundTianJing = table.Column<long>(type: "INTEGER", nullable: false),
                TianJing = table.Column<long>(type: "INTEGER", nullable: false),
                PotConstitution = table.Column<int>(type: "INTEGER", nullable: false),
                PotStrength = table.Column<int>(type: "INTEGER", nullable: false),
                PotEndurance = table.Column<int>(type: "INTEGER", nullable: false),
                PotAgility = table.Column<int>(type: "INTEGER", nullable: false),
                UnallocatedPotential = table.Column<int>(type: "INTEGER", nullable: false),
                AfkType = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                AfkMapId = table.Column<int>(type: "INTEGER", nullable: true),
                AfkStartedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                CurrentMapId = table.Column<int>(type: "INTEGER", nullable: false),
                CaveLevel = table.Column<int>(type: "INTEGER", nullable: false),
                SpiritArrayLevel = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Players", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_Players_WxId",
            table: "Players",
            column: "WxId",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Players");
        migrationBuilder.DropTable(name: "MessageDedups");
    }
}
