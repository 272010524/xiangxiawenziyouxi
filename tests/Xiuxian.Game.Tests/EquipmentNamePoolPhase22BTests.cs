using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests;

[Collection("Phase204Equipment")]
public sealed class EquipmentNamePoolPhase22BTests : IAsyncLifetime
{
    private static readonly string[] AncestorNames =
    [
        "莽荒神雷刀", "无间逍遥扇", "大日涅槃枪", "沧寒鸣玉琴", "天璇元屠剑", "鸿蒙冰皇扇",
        "八卦紫授仙衣", "玉清天元冠", "万法混天绫", "九彩琉璃镯", "夸父追日靴",
    ];

    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private NormalEquipmentForgeService _forge = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _forge = new NormalEquipmentForgeService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void Level1_30_Weapon_Picks_XinshouFazhang()
    {
        Assert.True(EquipmentNamePoolPicker.TryPick(_config, 5, "weapon", out var name, out _));
        Assert.Equal("新手法杖", name);
    }

    [Fact]
    public void Level31_60_Bracelet_Picks_JingangZhuo()
    {
        Assert.True(EquipmentNamePoolPicker.TryPick(_config, 45, "bracelet", out var name, out _));
        Assert.Equal("金刚镯", name);
    }

    [Fact]
    public void Level61_90_Weapon_Uses_YuansuZhang_NotWrongChar()
    {
        Assert.True(EquipmentNamePoolPicker.TryPick(_config, 75, "weapon", out var name, out _));
        Assert.Equal("元素杖", name);
        Assert.NotEqual("元素仗", name);
    }

    [Fact]
    public void Level91_110_Weapon_Pool_Contains_QiankunAndPoxu()
    {
        var pool = EquipmentNamePoolPicker.GetPoolNamesForLevel(_config, 100, "weapon");
        Assert.Contains("乾坤法杖", pool);
        Assert.Contains("破虚剑", pool);
    }

    [Fact]
    public void Level151_170_Weapon_Pool_Contains_CustomerNames()
    {
        var pool = EquipmentNamePoolPicker.GetPoolNamesForLevel(_config, 160, "weapon");
        Assert.Contains("九天雷煌塔", pool);
        Assert.Contains("圣曦神剑", pool);
        Assert.Contains("冰轮丸", pool);
        Assert.Contains("鬼头法杖", pool);
    }

    [Fact]
    public void Level271_280_Weapon_Pool_Contains_ChaosWeapons()
    {
        var pool = EquipmentNamePoolPicker.GetPoolNamesForLevel(_config, 275, "weapon");
        Assert.Contains("破界雷纹琴", pool);
        Assert.Contains("祖阳诛仙剑", pool);
        Assert.Contains("毁灭之剑", pool);
    }

    [Fact]
    public async Task GmGrant_UsesLevelBandNamePool()
    {
        const string wx = "gm22b1";
        await SeedGm(wx);
        var (ok, _) = await _forge.GmGrantEquipmentAsync(wx, "自己", "31", "A", "手镯");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        Assert.Equal("金刚镯", data.Bag[^1].Name);
    }

    [Fact]
    public async Task Forge_UsesLevelBandNamePool()
    {
        const string wx = "forge22b";
        var empty = new ZhengfaEquipmentData { NextBagId = 1 };
        var flags = new PlayerFlagsState
        {
            IsGm = false,
            BasicRootChosen = true,
            EquipmentJson = System.Text.Json.JsonSerializer.Serialize(empty),
        };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wx,
            NickName = "锻造测",
            Energy = 500,
            InventoryJson = """{"xuantie":9999}""",
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
        });
        await _db.SaveChangesAsync();
        var (ok, _) = await _forge.ForgeAsync(wx, "1", "武器");
        if (!ok)
        {
            for (var i = 0; i < 5; i++)
                await _forge.ForgeAsync(wx, "1", "武器");
            (_, _) = await _forge.ForgeAsync(wx, "1", "武器");
        }
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var names = EquipmentStateHelper.Load(p).Bag.Select(b => b.Name).ToList();
        Assert.Contains(names, n => n == "新手法杖");
        Assert.DoesNotContain(names, n => n.Contains('·'));
    }

    [Fact]
    public void NormalEquipment_NeverAncestorSetNames()
    {
        for (var i = 0; i < 200; i++)
        {
            var e = NormalEquipmentGenerator.Generate(_config, "271", "weapon");
            Assert.DoesNotContain(e.Name, AncestorNames);
        }
    }

    [Fact]
    public void NormalEquipment_NeverEx()
    {
        for (var i = 0; i < 50; i++)
        {
            var e = NormalEquipmentGenerator.Generate(_config, "1", "weapon");
            Assert.NotEqual("EX", e.Grade, StringComparer.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void NormalEquipment_NoLegacyRealmPrefixFormat()
    {
        for (var i = 0; i < 100; i++)
        {
            var e = NormalEquipmentGenerator.Generate(_config, "1", "weapon");
            Assert.DoesNotContain('·', e.Name);
            Assert.DoesNotContain("炼气", e.Name);
            Assert.DoesNotContain("青锋剑", e.Name);
        }
    }

    [Fact]
    public void Doctor_Catches_DuplicateName_InBand()
    {
        var json = """
            {"status":"active","bands":[{"minLevel":1,"maxLevel":10,"realmName":"t","slots":{"weapon":[{"name":"dup","description":"a"},{"name":"dup","description":"b"}]}}]}
            """;
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        Phase22BConfigValidation.Validate(doc.RootElement, "equipment_name_pools_by_level.json", "", report);
        Assert.Contains(report.Issues, e => e.Rule == "name-pool-dup" && e.IsError);
    }

    [Fact]
    public void Doctor_ActiveConfig_NoMissingPoolsBelow281()
    {
        var gameRoot = Path.Combine(RepoPaths.FindRepoRoot(), "data", "assets", "game");
        var poolsPath = Path.Combine(gameRoot, "equipment_name_pools_by_level.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(poolsPath));
        var report = new DoctorReport("test");
        Phase22BConfigValidation.Validate(doc.RootElement, "equipment_name_pools_by_level.json", gameRoot, report);
        Assert.DoesNotContain(report.Issues, i => i.Rule == "name-pool-missing" && i.IsError);
    }

    [Fact]
    public void Doctor_Catches_MissingPool_ForActiveRealmBelow281()
    {
        var pools = """{"status":"active","bands":[{"minLevel":50,"maxLevel":60,"realmName":"x","slots":{"weapon":[{"name":"a","description":"d"}]}}]}""";
        var realms = """{"status":"active","realmBands":[{"key":"1","minLevel":1,"maxLevel":10,"displayName":"a","statScale":1}]}""";
        using var pDoc = JsonDocument.Parse(pools);
        var report = new DoctorReport("test");
        var dir = Path.Combine(Path.GetTempPath(), "xiuxian-doctor-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "equipment_realms.json"), realms);
            Phase22BConfigValidation.Validate(pDoc.RootElement, "equipment_name_pools_by_level.json", dir, report);
            Assert.Contains(report.Issues, i => i.Rule == "name-pool-missing" && i.IsError);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Generate_SetsDescription_FromPool()
    {
        var e = NormalEquipmentGenerator.Generate(_config, "1", "weapon");
        Assert.Contains("新手法杖", e.Description);
        Assert.Contains("觉醒", e.Description);
    }

    private async Task SeedGm(string wx)
    {
        var empty = new ZhengfaEquipmentData { NextBagId = 1 };
        var flags = new PlayerFlagsState
        {
            IsGm = true,
            BasicRootChosen = true,
            EquipmentJson = System.Text.Json.JsonSerializer.Serialize(empty),
        };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wx,
            NickName = "GM",
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
        });
        await _db.SaveChangesAsync();
    }
}
