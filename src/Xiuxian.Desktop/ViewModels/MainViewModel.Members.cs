using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    public ObservableCollection<MemberRowViewModel> Members { get; } = new();
    public ObservableCollection<ItemPickOption> ItemOptions { get; } = new();

    public MemberRowViewModel? SelectedMember { get; private set; }
    public string MemberFilter { get; set; } = "";
    public string GrantItemKey { get; set; } = "lingcao";
    public ItemPickOption? SelectedGrantItem { get; private set; }
    public string GrantItemCount { get; set; } = "99";
    public string SetLevelValue { get; set; } = "1";
    public string GrantAllCount { get; set; } = "99";
    public string EditNickName { get; set; } = "";
    public string EditCultivation { get; set; } = "";
    public string EditSpiritStones { get; set; } = "";
    public string EditSpiritCrystals { get; set; } = "";
    public string EditBoundTianJing { get; set; } = "";
    public string EditTianJing { get; set; } = "";
    public string EditRedName { get; set; } = "";
    public string EditMaxMap { get; set; } = "";
    public string EditCurrentMap { get; set; } = "";
    public string MembersStatusText { get; private set; } = "";
    public string DatabasePathText { get; private set; } = "";

    public void SelectMember(MemberRowViewModel? member)
    {
        SelectedMember = member;
        if (member is not null)
        {
            SetLevelValue = member.Level.ToString();
            EditNickName = member.NickName;
            EditCultivation = member.Cultivation.ToString();
            EditSpiritStones = member.SpiritStones.ToString();
            EditSpiritCrystals = member.SpiritCrystals.ToString();
            EditBoundTianJing = member.BoundTianJing.ToString();
            EditTianJing = member.TianJing.ToString();
            EditRedName = member.RedName.ToString();
            EditMaxMap = member.MaxMapUnlocked.ToString();
            EditCurrentMap = member.CurrentMapId.ToString();
        }
        MembersUiChanged?.Invoke();
    }

    public async Task RefreshMembersAsync(CancellationToken cancellationToken = default)
    {
        var sp = _host.Services;
        if (sp is null)
        {
            await SetMembersStatusAsync("服务未启动，请重启程序");
            return;
        }

        try
        {
            await using var scope = sp.CreateAsyncScope();
            var paths = scope.ServiceProvider.GetRequiredService<DataPaths>();
            DatabasePathText = paths.DatabaseFile;

            var admin = scope.ServiceProvider.GetRequiredService<IPlayerAdminService>();
            var list = await admin.ListMembersAsync(cancellationToken);

            var filter = MemberFilter.Trim();
            if (!string.IsNullOrEmpty(filter))
            {
                list = list.Where(m =>
                        m.WxId.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        (m.NickName?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
                    .ToList();
            }

            var rows = list.Select(m => new MemberRowViewModel
            {
                Id = m.Id,
                WxId = m.WxId,
                NickName = m.NickName ?? "",
                Level = m.Level,
                RealmName = m.RealmName,
                Cultivation = m.Cultivation,
                ExpToNext = m.ExpToNext,
                SpiritStones = m.SpiritStones,
                SpiritCrystals = m.SpiritCrystals,
                BoundTianJing = m.BoundTianJing,
                TianJing = m.TianJing,
                RedName = m.RedName,
                MaxMapUnlocked = m.MaxMapUnlocked,
                CurrentMapId = m.CurrentMapId,
                CombatPower = m.CombatPower,
                IsGm = m.IsGm,
                AfkType = m.AfkType,
                UpdatedAtText = m.UpdatedAt.ToLocalTime().ToString("MM-dd HH:mm")
            }).ToList();

            await ApplyMembersOnUiAsync(rows, $"共 {rows.Count} 人 · 刷新 {DateTime.Now:HH:mm:ss}");
        }
        catch (Exception ex)
        {
            await ApplyMembersOnUiAsync([], $"加载失败：{ex.Message}");
        }
    }

    private Task ApplyMembersOnUiAsync(IReadOnlyList<MemberRowViewModel> rows, string status)
    {
        void Apply()
        {
            Members.Clear();
            foreach (var row in rows)
                Members.Add(row);
            MembersStatusText = status;
            MembersUiChanged?.Invoke();
        }

        if (_dispatcher.CheckAccess())
        {
            Apply();
            return Task.CompletedTask;
        }

        return _dispatcher.InvokeAsync(Apply).Task;
    }

    private Task SetMembersStatusAsync(string status)
    {
        void Apply()
        {
            MembersStatusText = status;
            MembersUiChanged?.Invoke();
        }

        if (_dispatcher.CheckAccess())
        {
            Apply();
            return Task.CompletedTask;
        }

        return _dispatcher.InvokeAsync(Apply).Task;
    }

    public void SetGrantItemSelection(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;
        var trimmed = key.Trim();
        if (GrantItemKey.Equals(trimmed, StringComparison.OrdinalIgnoreCase) &&
            SelectedGrantItem?.Key.Equals(trimmed, StringComparison.OrdinalIgnoreCase) == true)
            return;

        GrantItemKey = trimmed;
        SelectedGrantItem = ItemOptions.FirstOrDefault(o =>
            o.Key.Equals(GrantItemKey, StringComparison.OrdinalIgnoreCase));
        MembersUiChanged?.Invoke();
    }

    public void LoadItemOptions()
    {
        var sp = _host.Services;
        if (sp is null) return;
        try
        {
            using var scope = sp.CreateScope();
            var admin = scope.ServiceProvider.GetRequiredService<IPlayerAdminService>();
            var items = admin.GetAllItemDefinitions()
                .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(i => i.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();
            _dispatcher.Invoke(() =>
            {
                var prevKey = GrantItemKey;
                ItemOptions.Clear();
                foreach (var (key, name) in items)
                {
                    ItemOptions.Add(new ItemPickOption
                    {
                        Key = key,
                        Label = $"{name} | {key}"
                    });
                }

                SetGrantItemSelection(
                    ItemOptions.Any(o => o.Key.Equals(prevKey, StringComparison.OrdinalIgnoreCase))
                        ? prevKey
                        : ItemOptions.FirstOrDefault()?.Key ?? "lingcao");
            });
        }
        catch
        {
            // config not ready
        }
    }

    private async Task<(bool Ok, string Message)> RunAdminAsync(
        Func<IPlayerAdminService, string, CancellationToken, Task<(bool Ok, string Message)>> action,
        string wxId,
        CancellationToken cancellationToken)
    {
        var sp = _host.Services;
        if (sp is null) return (false, "服务未就绪");
        await using var scope = sp.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<IPlayerAdminService>();
        return await action(admin, wxId, cancellationToken);
    }

    public async Task ToggleGmForSelectedAsync()
    {
        if (SelectedMember is null) { await SetMembersStatusAsync("请先选中一名成员"); return; }
        var newGm = !SelectedMember.IsGm;
        var (_, msg) = await RunAdminAsync(
            (a, wx, ct) => a.SetGmAsync(wx, newGm, ct),
            SelectedMember.WxId,
            CancellationToken.None);
        await SetMembersStatusAsync(msg);
        await RefreshMembersAsync();
    }

    public async Task GrantItemToSelectedAsync()
    {
        if (SelectedMember is null) { await SetMembersStatusAsync("请先选中成员"); return; }
        if (!int.TryParse(GrantItemCount, out var count) || count <= 0)
        {
            await SetMembersStatusAsync("数量无效");
            return;
        }

        var key = (SelectedGrantItem?.Key ?? GrantItemKey).Trim();

        var (_, msg) = await RunAdminAsync(
            (a, wx, ct) => a.GrantItemAsync(wx, key, count, ct),
            SelectedMember.WxId,
            CancellationToken.None);
        await SetMembersStatusAsync(msg);
        await RefreshMembersAsync();
    }

    public async Task GrantAllItemsToSelectedAsync()
    {
        if (SelectedMember is null) { await SetMembersStatusAsync("请先选中成员"); return; }
        if (!int.TryParse(GrantAllCount, out var count) || count <= 0) count = 99;
        var (_, msg) = await RunAdminAsync(
            (a, wx, ct) => a.GrantAllItemsAsync(wx, count, ct),
            SelectedMember.WxId,
            CancellationToken.None);
        await SetMembersStatusAsync(msg);
        await RefreshMembersAsync();
    }

    public async Task SetLevelForSelectedAsync()
    {
        if (SelectedMember is null) { await SetMembersStatusAsync("请先选中成员"); return; }
        if (!int.TryParse(SetLevelValue, out var level))
        {
            await SetMembersStatusAsync("等级无效");
            return;
        }

        var (_, msg) = await RunAdminAsync(
            (a, wx, ct) => a.SetLevelAsync(wx, level, ct),
            SelectedMember.WxId,
            CancellationToken.None);
        await SetMembersStatusAsync(msg);
        await RefreshMembersAsync();
    }

    public async Task SaveProfileForSelectedAsync()
    {
        if (SelectedMember is null) { await SetMembersStatusAsync("请先选中成员"); return; }
        long? cult = long.TryParse(EditCultivation, out var c) ? c : null;
        long? stones = long.TryParse(EditSpiritStones, out var s) ? s : null;
        long? crystals = long.TryParse(EditSpiritCrystals, out var sc) ? sc : null;
        long? bt = long.TryParse(EditBoundTianJing, out var b) ? b : null;
        long? tj = long.TryParse(EditTianJing, out var t) ? t : null;
        int? red = int.TryParse(EditRedName, out var r) ? r : null;
        int? maxMap = int.TryParse(EditMaxMap, out var mm) ? mm : null;
        int? curMap = int.TryParse(EditCurrentMap, out var cm) ? cm : null;
        int? level = int.TryParse(SetLevelValue, out var lv) ? lv : null;

        var edit = new PlayerProfileEditDto
        {
            WxId = SelectedMember.WxId,
            NickName = EditNickName,
            Level = level,
            Cultivation = cult,
            SpiritStones = stones,
            SpiritCrystals = crystals,
            BoundTianJing = bt,
            TianJing = tj,
            RedName = red,
            MaxMapUnlocked = maxMap,
            CurrentMapId = curMap
        };
        var (_, msg) = await RunAdminAsync(
            (a, _, ct) => a.UpdateProfileAsync(edit, ct),
            SelectedMember.WxId,
            CancellationToken.None);
        await SetMembersStatusAsync(msg);
        await RefreshMembersAsync();
    }
}
