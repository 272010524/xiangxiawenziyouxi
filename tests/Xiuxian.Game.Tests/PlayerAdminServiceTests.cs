using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Admin;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class PlayerAdminServiceTests
{
    [Fact]
    public async Task ListMembersPaged_DefaultSort_WorksWithSqliteDateTimeOffset()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var setup = new XiuxianDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            setup.Players.AddRange(
                NewPlayer("wx-a", "甲", DateTimeOffset.UtcNow.AddMinutes(-2)),
                NewPlayer("wx-b", "乙", DateTimeOffset.UtcNow));
            await setup.SaveChangesAsync();
        }

        await using var db = new XiuxianDbContext(options);
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        var service = new PlayerAdminService(db, config, new FixedEndgameService());

        var page = await service.ListMembersPagedAsync(new PagedMembersQuery(Page: 1, PageSize: 20));

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(["乙", "甲"], page.Items.Select(x => x.NickName!).ToArray());
    }

    private static PlayerEntity NewPlayer(string wxId, string nickName, DateTimeOffset updatedAt) =>
        new()
        {
            WxId = wxId,
            NickName = nickName,
            Level = 1,
            RealmName = "觉醒境",
            CreatedAt = updatedAt,
            UpdatedAt = updatedAt
        };

    private sealed class FixedEndgameService : IEndgameService
    {
        public Task<int> GetMaxLevelAsync(string wxId, CancellationToken cancellationToken = default) =>
            Task.FromResult(999);

        public Task<string?> GetLevelCapMessageAsync(string wxId, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(null);

        public Task<string> ShowAscensionAsync(string wxId, CancellationToken cancellationToken = default) =>
            Task.FromResult("");

        public Task<(bool Ok, string Reply)> BreakthroughAsync(
            string wxId,
            string stageKey,
            CancellationToken cancellationToken = default) =>
            Task.FromResult((false, ""));

        public Task<(bool Ok, string Reply)> ChoosePathAsync(
            string wxId,
            string pathLabel,
            CancellationToken cancellationToken = default) =>
            Task.FromResult((false, ""));
    }
}
