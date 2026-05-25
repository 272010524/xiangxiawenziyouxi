using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260525100000_PlayerTrades")]
public partial class PlayerTrades : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PlayerTrades",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                FromWxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                ToWxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                OfferJson = table.Column<string>(type: "TEXT", nullable: false),
                RequestJson = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_PlayerTrades", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_PlayerTrades_FromWxId_Status",
            table: "PlayerTrades",
            columns: new[] { "FromWxId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_PlayerTrades_ToWxId_Status",
            table: "PlayerTrades",
            columns: new[] { "ToWxId", "Status" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "PlayerTrades");
}
