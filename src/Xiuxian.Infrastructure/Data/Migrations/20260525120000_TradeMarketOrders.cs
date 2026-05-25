using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260525120000_TradeMarketOrders")]
public partial class TradeMarketOrders : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TradeMarketOrders",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                SellerWxId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                Side = table.Column<string>(type: "TEXT", maxLength: 8, nullable: false),
                AssetType = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                AssetKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                QuantityRemaining = table.Column<int>(type: "INTEGER", nullable: false),
                TotalPriceStones = table.Column<long>(type: "INTEGER", nullable: false),
                UnitPriceStones = table.Column<long>(type: "INTEGER", nullable: false),
                EscrowJson = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_TradeMarketOrders", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_TradeMarketOrders_Status_Asset",
            table: "TradeMarketOrders",
            columns: new[] { "Status", "AssetType", "AssetKey" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "TradeMarketOrders");
}
