using Microsoft.EntityFrameworkCore;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Infrastructure.Data;

public sealed class XiuxianDbContext(DbContextOptions<XiuxianDbContext> options) : DbContext(options)
{
    public DbSet<PlayerEntity> Players => Set<PlayerEntity>();
    public DbSet<GuildEntity> Guilds => Set<GuildEntity>();
    public DbSet<PartyEntity> Parties => Set<PartyEntity>();
    public DbSet<MessageDedupEntity> MessageDedups => Set<MessageDedupEntity>();
    public DbSet<SpiritVeinSlotEntity> SpiritVeinSlots => Set<SpiritVeinSlotEntity>();
    public DbSet<PlayerTradeEntity> PlayerTrades => Set<PlayerTradeEntity>();
    public DbSet<TradeMarketOrderEntity> TradeMarketOrders => Set<TradeMarketOrderEntity>();
    public DbSet<KunlunServerStateEntity> KunlunServerStates => Set<KunlunServerStateEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.WxId).IsUnique();
            e.Property(x => x.WxId).HasMaxLength(128);
            e.Property(x => x.NickName).HasMaxLength(128);
            e.Property(x => x.RealmName).HasMaxLength(64);
            e.Property(x => x.AfkType).HasMaxLength(32);
        });

        modelBuilder.Entity<PartyEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.LeaderWxId).HasMaxLength(128);
            e.Property(x => x.Purpose).HasMaxLength(32);
        });

        modelBuilder.Entity<GuildEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(64);
            e.Property(x => x.LeaderWxId).HasMaxLength(128);
        });

        modelBuilder.Entity<MessageDedupEntity>(e =>
        {
            e.HasKey(x => x.MessageId);
            e.Property(x => x.MessageId).HasMaxLength(128);
        });

        modelBuilder.Entity<SpiritVeinSlotEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TierKey, x.SlotIndex }).IsUnique();
            e.Property(x => x.TierKey).HasMaxLength(16);
            e.Property(x => x.HolderWxId).HasMaxLength(128);
            e.Property(x => x.HolderNickName).HasMaxLength(128);
        });

        modelBuilder.Entity<PlayerTradeEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.FromWxId).HasMaxLength(128);
            e.Property(x => x.ToWxId).HasMaxLength(128);
            e.Property(x => x.Status).HasMaxLength(16);
            e.HasIndex(x => new { x.FromWxId, x.Status });
            e.HasIndex(x => new { x.ToWxId, x.Status });
        });

        modelBuilder.Entity<TradeMarketOrderEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.SellerWxId).HasMaxLength(128);
            e.Property(x => x.Side).HasMaxLength(8);
            e.Property(x => x.AssetType).HasMaxLength(16);
            e.Property(x => x.AssetKey).HasMaxLength(64);
            e.Property(x => x.Status).HasMaxLength(16);
            e.HasIndex(x => new { x.Status, x.AssetType, x.AssetKey });
        });

        modelBuilder.Entity<KunlunServerStateEntity>(e =>
        {
            e.HasKey(x => x.Id);
        });
    }
}
