using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Kunlun;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

/// <summary>阶段 15.1：昆仑山 + 战场基础本地集成冒烟（服务层 + 命令注册门禁）。</summary>
public sealed class Phase151IntegrationSmokeTests : IAsyncLifetime
{
    private static readonly string[] ForbiddenCommands =
    [
        "匹配战场", "取消匹配战场", "创建战场队伍", "邀请战场组队", "同意战场",
        "战场队伍", "我方战场", "敌方战场", "移动战场", "复活",
        "昆仑试炼", "创建试炼队伍", "开启试炼", "即时试炼"
    ];

    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private KunlunService _kunlun = null!;
    private BattlefieldService _bf = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _db.KunlunServerStates.Add(new KunlunServerStateEntity { Id = 1 });
        await _db.SaveChangesAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _kunlun = new KunlunService(_db, _config, (_, _) => 18);
        _bf = new BattlefieldService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void Config_KunlunHerb39_IsZaohuaQinglian()
    {
        var herb = _config.KunlunDonation.Categories.First(c => c.Key == "herb");
        var entry = herb.Pages.SelectMany(p => p.Entries).First(e => e.ListIndex == 39);
        Assert.Equal("造化青莲", entry.Label);
        Assert.Equal("zaohua_qinglian", entry.ItemKey);
    }

    [Fact]
    public void Config_BattlefieldShop_HasNineDistinctIds()
    {
        var ids = _config.BattlefieldShop.Entries.Select(e => e.Id).ToList();
        Assert.Equal(9, ids.Count);
        Assert.Equal(Enumerable.Range(1, 9), ids.OrderBy(x => x));
        Assert.Equal("神级武将", _config.BattlefieldShop.Entries.First(e => e.Id == 9).Name);
    }

    [Fact]
    public void Config_BattlefieldRules_ActiveMatchFieldsPresent()
    {
        Assert.Equal(8, _config.BattlefieldRules.BattleDurationMinutes);
        Assert.Equal(3, _config.BattlefieldRules.MeritPerPlayerKill);
        Assert.Equal(70, _config.BattlefieldRules.WeeklyMatchLimit);
    }

    [Fact]
    public void ClosedCommands_NotInHandlerSources()
    {
        var handlersDir = Path.Combine(RepoPaths.FindRepoRoot(), "src", "Xiuxian.Game.Commands", "Handlers");
        var sources = Directory.GetFiles(handlersDir, "*.cs", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .ToList();
        var blob = string.Join('\n', sources);
        foreach (var forbidden in ForbiddenCommands)
            Assert.DoesNotContain($"Name => \"{forbidden}\"", blob, StringComparison.Ordinal);
        Assert.DoesNotContain("Name => \"A\"", blob, StringComparison.Ordinal);
    }

    [Fact]
    public void NoBattlefieldMatchHostedService_Registered()
    {
        var coreExt = Path.Combine(RepoPaths.FindRepoRoot(), "src", "Xiuxian.Game.Core", "ServiceCollectionExtensions.cs");
        var text = File.ReadAllText(coreExt);
        Assert.DoesNotContain("BattlefieldMatch", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("KunlunTrial", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Kunlun_Home_ShowsContributionMenus_NoWrongOrgName()
    {
        await SeedKunlunAsync();
        var text = await _kunlun.ShowKunlunAsync("wx-p151");
        Assert.Contains("声望", text);
        Assert.Contains("个人贡献", text);
        Assert.Contains("全服贡献", text);
        Assert.Contains("昆仑山捐献", text);
        Assert.Contains("昆仑山兑换", text);
        Assert.Contains("领取昆仑山", text);
        Assert.DoesNotContain("天道宗", text);
        Assert.DoesNotContain("昆山山", text);
    }

    [Fact]
    public async Task Kunlun_HerbPage_ShowsEntry39_ZaohuaQinglian()
    {
        await SeedKunlunAsync();
        var text = await _kunlun.ShowDonateCategoryAsync("wx-p151", "herb", 1);
        Assert.Contains("39.造化青莲", text);
    }

    [Fact]
    public async Task Battlefield_Home_Rules_NoBestOfThreePrimary()
    {
        await SeedBattlefieldAsync();
        var home = await _bf.ShowBattlefieldAsync("wx-p151");
        Assert.Contains("征伐", home);
        Assert.Contains("赛季战功", home);
        Assert.Contains("战功阁", home);
        Assert.Contains("本周对局", home);
        Assert.DoesNotContain("三局二胜", home);
        Assert.DoesNotContain("击杀+6", home);

        var rules = await _bf.ShowRulesAsync();
        Assert.Contains("8分钟", rules);
        Assert.Contains("+3战功", rules);
        Assert.Contains("取消三局二胜", rules);
        Assert.Contains("70%", rules);

        var cmds = await _bf.ShowCommandsAsync();
        Assert.Contains("暂未开放", cmds);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(8, true)]
    [InlineData(12, true)]
    [InlineData(14, true)]
    public async Task Battlefield_WeeklyRewards_ByRank(int rankId, bool expectReward)
    {
        var wx = $"wx-wk-{rankId}";
        await SeedBattlefieldAsync(wx, rankId: rankId, merit: 0, seasonMerit: 0);
        var (ok, _) = await _bf.ClaimWeeklyRewardAsync(wx);
        if (!expectReward)
        {
            Assert.False(ok);
            return;
        }
        Assert.True(ok);
        var u = await _db.Players.FirstAsync(x => x.WxId == wx);
        if (rankId == 3)
        {
            Assert.Equal(50, u.BattlefieldMerit);
            Assert.Equal(50, u.SeasonBattlefieldMerit);
        }
        else if (rankId >= 4)
        {
            Assert.True(u.BattlefieldMerit > 0);
            Assert.True(u.SeasonBattlefieldMerit > 0);
            Assert.Equal(u.BattlefieldMerit, u.SeasonBattlefieldMerit);
        }
    }

    [Fact]
    public async Task Kunlun_WeeklyClaim_Legend_DoesNotIncreaseServerContribution()
    {
        var p = await SeedKunlunAsync(rep: 80000);
        var serverBefore = (await _db.KunlunServerStates.FirstAsync()).TotalContribution;
        var (ok, reply) = await _kunlun.ClaimWeeklyAsync("wx-p151");
        Assert.True(ok);
        Assert.Contains("50000", reply);
        Assert.Contains("昆仑山心法真解", reply);
        Assert.Contains("鸿蒙仙气", reply);
        var serverAfter = (await _db.KunlunServerStates.FirstAsync()).TotalContribution;
        Assert.Equal(serverBefore, serverAfter);
        var u = await _db.Players.FirstAsync(x => x.WxId == "wx-p151");
        Assert.True(u.KunlunFeathers >= 50000);
    }

    [Fact]
    public async Task Kunlun_Donate39_UsesZaohuaItemKey()
    {
        var p = await SeedKunlunAsync();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "zaohua_qinglian", 5);
        InventoryHelper.Save(p, inv);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _kunlun.DonateMaterialAsync("wx-p151", "herb", 39, 2);
        Assert.True(ok);
        Assert.Contains("造化青莲", reply);
    }

    [Fact]
    public async Task Battlefield_Compensation_ClearsStreak_OnClaim()
    {
        var p = await SeedBattlefieldAsync();
        var aux = BattlefieldStateHelper.LoadAux(p);
        aux.WinStreak = 5;
        BattlefieldStateHelper.SaveAux(p, aux);
        await _db.SaveChangesAsync();
        var (ok, _) = await _bf.ClaimCompensationAsync("wx-p151");
        Assert.True(ok);
        var u = await _db.Players.FirstAsync(x => x.WxId == "wx-p151");
        var aux2 = BattlefieldStateHelper.LoadAux(u);
        Assert.Equal(0, aux2.WinStreak);
        Assert.Equal(0, aux2.LoseStreak);
    }

    private async Task<PlayerEntity> SeedKunlunAsync(int rep = 3500, int feathers = 100000)
    {
        var p = new PlayerEntity
        {
            WxId = "wx-p151",
            Level = 91,
            KunlunReputation = rep,
            KunlunFeathers = feathers,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        return p;
    }

    private async Task<PlayerEntity> SeedBattlefieldAsync(
        string wxId = "wx-p151",
        int rankId = 3, int merit = 500, int seasonMerit = 1000, int stars = 5)
    {
        var p = new PlayerEntity
        {
            WxId = wxId,
            Level = 100,
            BattlefieldRankId = rankId,
            BattlefieldStage = 1,
            BattlefieldStars = stars,
            BattlefieldMerit = merit,
            SeasonBattlefieldMerit = seasonMerit,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        return p;
    }
}
