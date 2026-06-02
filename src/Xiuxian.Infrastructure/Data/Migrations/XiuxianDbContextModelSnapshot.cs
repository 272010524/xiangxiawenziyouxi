using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Xiuxian.Infrastructure.Data.Entities;

#nullable disable

namespace Xiuxian.Infrastructure.Data.Migrations;

[DbContext(typeof(XiuxianDbContext))]
partial class XiuxianDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.11");

        modelBuilder.Entity<MessageDedupEntity>(b =>
        {
            b.Property<string>("MessageId").HasMaxLength(128);
            b.HasKey("MessageId");
            b.Property<DateTimeOffset>("ReceivedAt");
            b.ToTable("MessageDedups");
        });

        modelBuilder.Entity<PlayerEntity>(b =>
        {
            b.Property<long>("Id");
            b.HasKey("Id");
            b.Property<string>("WxId").IsRequired().HasMaxLength(128);
            b.HasIndex("WxId").IsUnique();
            b.Property<string>("NickName").HasMaxLength(128);
            b.Property<int>("Level");
            b.Property<string>("RealmName").IsRequired().HasMaxLength(64);
            b.Property<long>("Cultivation");
            b.Property<long>("SpiritStones");
            b.Property<long>("SpiritCrystals");
            b.Property<long>("BoundTianJing");
            b.Property<long>("TianJing");
            b.Property<int>("PotConstitution");
            b.Property<int>("PotStrength");
            b.Property<int>("PotEndurance");
            b.Property<int>("PotAgility");
            b.Property<int>("UnallocatedPotential");
            b.Property<string>("AfkType").HasMaxLength(32);
            b.Property<int?>("AfkMapId");
            b.Property<DateTimeOffset?>("AfkStartedAt");
            b.Property<int>("CurrentMapId");
            b.Property<int>("CaveLevel");
            b.Property<int>("SpiritArrayLevel");
            b.Property<int>("MineLevel");
            b.Property<int>("MineExp");
            b.Property<int>("HerbLevel");
            b.Property<int>("HerbExp");
            b.Property<int>("ForgeLevel");
            b.Property<int>("ForgeExp");
            b.Property<int>("AlchemyLevel");
            b.Property<int>("AlchemyExp");
            b.Property<int>("Energy");
            b.Property<int>("CurrentMineAreaId");
            b.Property<int>("CurrentHerbAreaId");
            b.Property<string>("InventoryJson");
            b.Property<string>("PillDailyJson");
            b.Property<string>("EquippedWeaponJson");
            b.Property<string>("EquippedArmorJson");
            b.Property<DateTimeOffset>("CreatedAt");
            b.Property<DateTimeOffset>("UpdatedAt");
            b.Property<string>("KunlunTrialJson").IsRequired();
            b.ToTable("Players");
        });
    }
}
