using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260530120000_V13KunlunReputation")]
public partial class V13KunlunReputation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "KunlunReputation",
            table: "Players",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "KunlunDonationDailyJson",
            table: "Players",
            type: "TEXT",
            nullable: false,
            defaultValue: "{}");

        migrationBuilder.AddColumn<string>(
            name: "KunlunWeeklyClaimIsoWeek",
            table: "Players",
            type: "TEXT",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "KunlunServerStates",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                TotalContribution = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KunlunServerStates", x => x.Id);
            });

        migrationBuilder.Sql("INSERT INTO \"KunlunServerStates\" (\"Id\", \"TotalContribution\") VALUES (1, 0);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "KunlunServerStates");
        migrationBuilder.DropColumn(name: "KunlunReputation", table: "Players");
        migrationBuilder.DropColumn(name: "KunlunDonationDailyJson", table: "Players");
        migrationBuilder.DropColumn(name: "KunlunWeeklyClaimIsoWeek", table: "Players");
    }
}
