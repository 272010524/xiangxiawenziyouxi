using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
[Migration("20260524210000_V15ConstitutionDomain")]
public partial class V15ConstitutionDomain : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ConstitutionKey", table: "Players", type: "TEXT", maxLength: 32,
            nullable: false, defaultValue: "innate");
        migrationBuilder.AddColumn<string>(
            name: "ConstitutionJson", table: "Players", type: "TEXT", nullable: false, defaultValue: "{}");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ConstitutionKey", table: "Players");
        migrationBuilder.DropColumn(name: "ConstitutionJson", table: "Players");
    }
}
