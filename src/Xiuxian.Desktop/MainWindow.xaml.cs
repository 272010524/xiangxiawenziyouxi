using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Xiuxian.Desktop.ViewModels;

namespace Xiuxian.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    /// <summary>为 true 时新日志到达后滚到顶部（最新在上）；用户手动下滚后自动关闭。</summary>
    private bool _logFollowNewest = true;
    private bool _suppressLogScrollTrack;
    private bool _suppressGrantItemSelectionSync;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        _vm.StateChanged += OnStateChanged;
        _vm.MembersUiChanged += OnMembersUiChanged;
        _vm.ConfigStateChanged += OnConfigStateChanged;
        _vm.LogTextUpdated += OnLogTextUpdated;
        _vm.LogsCleared += OnLogsCleared;
        MembersGrid.ItemsSource = _vm.Members;
        GrantItemCombo.ItemsSource = _vm.ItemOptions;
        GrantItemCombo.DisplayMemberPath = "Label";
        GrantItemCombo.SelectedValuePath = "Key";
        UpdateLogFollowButton();
        RefreshShell();
        RefreshMembersPanel();
        SetActiveNav(DashboardPage.Home);
    }

    private void OnStateChanged() => Dispatcher.Invoke(RefreshShell);

    private void OnMembersUiChanged() => Dispatcher.Invoke(RefreshMembersPanel);

    private void OnConfigStateChanged() => Dispatcher.Invoke(RefreshConfigPanel);

    private void OnLogTextUpdated(string text) => Dispatcher.Invoke(() =>
    {
        var preserveSelection = LogTextBox.IsKeyboardFocusWithin && LogTextBox.SelectionLength > 0;
        var selStart = LogTextBox.SelectionStart;
        var selLength = LogTextBox.SelectionLength;

        double scrollRatio = 0;
        var hadScroll = LogScrollViewer.ExtentHeight > LogScrollViewer.ViewportHeight + 1;
        if (!_logFollowNewest && hadScroll)
        {
            var range = LogScrollViewer.ExtentHeight - LogScrollViewer.ViewportHeight;
            scrollRatio = range > 0 ? LogScrollViewer.VerticalOffset / range : 0;
        }

        LogTextBox.Text = text;

        if (preserveSelection)
        {
            LogTextBox.SelectionStart = Math.Min(selStart, LogTextBox.Text.Length);
            LogTextBox.SelectionLength = selLength;
        }
        else
        {
            LogTextBox.SelectionStart = 0;
            LogTextBox.SelectionLength = 0;
        }

        _suppressLogScrollTrack = true;
        LogScrollViewer.UpdateLayout();
        if (_logFollowNewest)
        {
            LogScrollViewer.ScrollToTop();
        }
        else if (hadScroll)
        {
            var range = LogScrollViewer.ExtentHeight - LogScrollViewer.ViewportHeight;
            LogScrollViewer.ScrollToVerticalOffset(scrollRatio * Math.Max(0, range));
        }

        _suppressLogScrollTrack = false;
    });

    private void OnLogsCleared() => Dispatcher.Invoke(() =>
    {
        LogTextBox.Clear();
        _logFollowNewest = true;
        UpdateLogFollowButton();
        _suppressLogScrollTrack = true;
        LogScrollViewer.ScrollToTop();
        _suppressLogScrollTrack = false;
    });

    private void OnLogScrollChanged(object sender, System.Windows.Controls.ScrollChangedEventArgs e)
    {
        if (_suppressLogScrollTrack || e.VerticalChange == 0)
            return;

        _logFollowNewest = LogScrollViewer.VerticalOffset <= 2.0;
        UpdateLogFollowButton();
    }

    private void OnLogFollowNewest(object sender, RoutedEventArgs e)
    {
        _logFollowNewest = true;
        UpdateLogFollowButton();
        _suppressLogScrollTrack = true;
        LogScrollViewer.ScrollToTop();
        _suppressLogScrollTrack = false;
    }

    private void UpdateLogFollowButton()
    {
        if (LogFollowNewestBtn is null)
            return;
        LogFollowNewestBtn.Content = _logFollowNewest ? "跟随最新 ✓" : "跟随最新";
        LogFollowNewestBtn.Opacity = _logFollowNewest ? 1.0 : 0.75;
    }

    private void RefreshShell()
    {
        StatusText.Text = _vm.ConnectionStatusText;
        CallbackUrlText.Text = _vm.CallbackUrl;
        TcpInboundText.Text = _vm.TcpInboundUrl;
        HookApiText.Text = _vm.HookApiUrl;
        LastCallbackText.Text = _vm.LastCallbackText;
        TotalCallbacksText.Text = _vm.TotalCallbacksText;
        PlayerCountText.Text = _vm.RegisteredPlayerCount.ToString("N0");
        if (BoundGroupCountText is not null)
            BoundGroupCountText.Text = _vm.BoundGroupCount.ToString();
        if (HookStatusMetricText is not null)
            HookStatusMetricText.Text = _vm.ConnectionStatusText.TrimStart('●', '○', ' ').Trim();
        if (HookStatusBadgeText is not null)
            HookStatusBadgeText.Text = _vm.ConnectionStatusText;
        if (CallbackMetricText is not null)
            CallbackMetricText.Text = _vm.TotalCallbacksText;
        if (DataPathsHintText is not null)
            DataPathsHintText.Text = _vm.DataPathsHintText;
        CallbackHintText.Text = _vm.CallbackHintText;
        BoundGroupText.Text = _vm.BoundGroupText;
        if (BotSettingsPathText is not null)
            BotSettingsPathText.Text = _vm.BotSettingsPathText;
        if (BindGroupInputBox.Text != _vm.BindGroupInput)
            BindGroupInputBox.Text = _vm.BindGroupInput;
        RecentGroupCombo.ItemsSource = _vm.RecentGroupOptions;
        SwitchOldGroupCombo.ItemsSource = _vm.BoundGroupOptions;
        LogPathText.Text = $"{_vm.LogDirectoryText}\n{_vm.LogFileHintText}";

        HomePanel.Visibility = _vm.CurrentPage == DashboardPage.Home ? Visibility.Visible : Visibility.Collapsed;
        MembersPanel.Visibility = _vm.CurrentPage == DashboardPage.Members ? Visibility.Visible : Visibility.Collapsed;
        ConfigPanel.Visibility = _vm.CurrentPage == DashboardPage.Config ? Visibility.Visible : Visibility.Collapsed;
        LogsPanel.Visibility = _vm.CurrentPage == DashboardPage.Logs ? Visibility.Visible : Visibility.Collapsed;

        if (_vm.CurrentPage == DashboardPage.Members)
            RefreshMembersPanel();
    }

    private void RefreshMembersPanel()
    {
        MembersStatusText.Text = _vm.MembersStatusText;
        DatabasePathText.Text = string.IsNullOrEmpty(_vm.DatabasePathText)
            ? ""
            : $"数据库：{_vm.DatabasePathText}";
        if (GrantCountBox.Text != _vm.GrantItemCount)
            GrantCountBox.Text = _vm.GrantItemCount;
        if (GrantAllCountBox.Text != _vm.GrantAllCount)
            GrantAllCountBox.Text = _vm.GrantAllCount;
        if (SetLevelBox.Text != _vm.SetLevelValue)
            SetLevelBox.Text = _vm.SetLevelValue;

        SyncGrantItemComboSelection();

        var sel = _vm.SelectedMember;
        SelectedMemberText.Text = sel is null
            ? "请在上方列表选择一名玩家"
            : $"{sel.DisplayNick}  |  {sel.WxId}  |  {sel.LevelText} {sel.RealmName}  |  战力 {sel.CombatPower:N0}  {(sel.IsGm ? "【GM】" : "")}";

        if (EditNickBox is not null && _vm.SelectedMember is not null)
        {
            if (EditNickBox.Text != _vm.EditNickName) EditNickBox.Text = _vm.EditNickName;
            if (EditCultBox.Text != _vm.EditCultivation) EditCultBox.Text = _vm.EditCultivation;
            if (EditStonesBox.Text != _vm.EditSpiritStones) EditStonesBox.Text = _vm.EditSpiritStones;
            if (EditCrystalBox.Text != _vm.EditSpiritCrystals) EditCrystalBox.Text = _vm.EditSpiritCrystals;
            if (EditBoundTjBox.Text != _vm.EditBoundTianJing) EditBoundTjBox.Text = _vm.EditBoundTianJing;
            if (EditTjBox.Text != _vm.EditTianJing) EditTjBox.Text = _vm.EditTianJing;
            if (EditRedBox.Text != _vm.EditRedName) EditRedBox.Text = _vm.EditRedName;
            if (EditMaxMapBox.Text != _vm.EditMaxMap) EditMaxMapBox.Text = _vm.EditMaxMap;
            if (EditCurMapBox.Text != _vm.EditCurrentMap) EditCurMapBox.Text = _vm.EditCurrentMap;
        }
    }

    private void SyncGrantItemComboSelection()
    {
        if (GrantItemCombo.IsDropDownOpen)
            return;

        var key = _vm.GrantItemKey;
        if (GrantItemCombo.SelectedValue is string current &&
            current.Equals(key, StringComparison.OrdinalIgnoreCase))
            return;

        _suppressGrantItemSelectionSync = true;
        try
        {
            GrantItemCombo.SelectedValue = key;
            if (GrantItemCombo.SelectedItem is null && _vm.SelectedGrantItem is not null)
                GrantItemCombo.SelectedItem = _vm.SelectedGrantItem;
        }
        finally
        {
            _suppressGrantItemSelectionSync = false;
        }
    }

    private void OnGrantItemSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressGrantItemSelectionSync)
            return;
        if (GrantItemCombo.SelectedValue is not string key || string.IsNullOrWhiteSpace(key))
            return;
        _vm.SetGrantItemSelection(key);
    }

    private void RefreshConfigPanel()
    {
        if (ConfigStatusText is not null)
            ConfigStatusText.Text = _vm.ConfigStatusText;
        if (ConfigFormList is not null)
            ConfigFormList.ItemsSource = _vm.ConfigFormFields;
        if (ConfigFileList is not null && ConfigFileList.ItemsSource != _vm.ConfigFileOptions)
            ConfigFileList.ItemsSource = _vm.ConfigFileOptions;
        if (ConfigFilterBox is not null && ConfigFilterBox.Text != _vm.ConfigCollectionFilter)
            ConfigFilterBox.Text = _vm.ConfigCollectionFilter;
    }

    private void SetActiveNav(DashboardPage page)
    {
        NavHomeBtn.Style = page == DashboardPage.Home
            ? (Style)FindResource("NavButtonActiveStyle")
            : (Style)FindResource("NavButtonStyle");
        NavMembersBtn.Style = page == DashboardPage.Members
            ? (Style)FindResource("NavButtonActiveStyle")
            : (Style)FindResource("NavButtonStyle");
        NavConfigBtn.Style = page == DashboardPage.Config
            ? (Style)FindResource("NavButtonActiveStyle")
            : (Style)FindResource("NavButtonStyle");
        NavLogsBtn.Style = page == DashboardPage.Logs
            ? (Style)FindResource("NavButtonActiveStyle")
            : (Style)FindResource("NavButtonStyle");
        _vm.NavigateTo(page);
        if (page == DashboardPage.Config)
        {
            _vm.LoadConfigFileList();
            ConfigFileList.ItemsSource = _vm.ConfigFileOptions;
        }
        RefreshShell();
    }

    private void OnNavHome(object sender, RoutedEventArgs e) => SetActiveNav(DashboardPage.Home);

    private void OnNavMembers(object sender, RoutedEventArgs e) => SetActiveNav(DashboardPage.Members);

    private void OnNavConfig(object sender, RoutedEventArgs e) => SetActiveNav(DashboardPage.Config);

    private void OnNavLogs(object sender, RoutedEventArgs e) => SetActiveNav(DashboardPage.Logs);

    private void OnCopyInject(object sender, RoutedEventArgs e)
    {
        try
        {
            var cmd = _vm.RefreshInjectCommandText();
            var ok = _vm.TryCopyInjectToClipboard();
            if (ok)
            {
                MessageBox.Show("Inject 命令已复制到剪贴板。", "复制 Inject",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            new InjectCommandDialog(cmd, this).ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"操作失败：{ex.Message}", "复制 Inject", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnClearLogs(object sender, RoutedEventArgs e) => _vm.ClearLogs();

    private async void OnSyncChatRooms(object sender, RoutedEventArgs e)
    {
        try
        {
            await _vm.SyncChatRoomsFromWeChatAsync();
            RefreshShell();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"同步失败：{ex.Message}", "同步群列表", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnBindGroup(object sender, RoutedEventArgs e)
    {
        _vm.BindGroupInput = BindGroupInputBox.Text;
        _vm.BindGroupFromUi();
    }

    private void OnUnbindGroup(object sender, RoutedEventArgs e)
    {
        _vm.BindGroupInput = BindGroupInputBox.Text;
        _vm.UnbindGroupFromUi();
    }

    private void OnUnbindAll(object sender, RoutedEventArgs e)
    {
        BindGroupInputBox.Text = "";
        _vm.BindGroupInput = "";
        _vm.UnbindAllFromUi();
    }

    private void OnSwitchBoundGroup(object sender, RoutedEventArgs e)
    {
        _vm.SwitchOldGroupInput = ExtractIdFromCombo(SwitchOldGroupCombo.Text);
        _vm.SwitchNewGroupInput = SwitchNewGroupBox.Text;
        _vm.SwitchBoundGroupFromUi();
        RefreshShell();
    }

    private void OnSwitchOldGroupSelected(object sender, SelectionChangedEventArgs e)
    {
        if (SwitchOldGroupCombo.SelectedItem is string s)
            _vm.SwitchOldGroupInput = ExtractIdFromCombo(s);
    }

    private void OnOpenLogFolder(object sender, RoutedEventArgs e)
    {
        try
        {
            var dir = _vm.LogDirectoryText;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;
            Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法打开目录：{ex.Message}", "日志目录", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string ExtractIdFromCombo(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var idx = text.LastIndexOf('|');
        return idx >= 0 ? text[(idx + 1)..].Trim() : text.Trim();
    }

    private void OnRecentGroupSelected(object sender, SelectionChangedEventArgs e)
    {
        if (RecentGroupCombo.SelectedItem is string s)
        {
            var id = s.Contains('|') ? s[(s.LastIndexOf('|') + 1)..].Trim() : s;
            BindGroupInputBox.Text = id;
            _vm.BindGroupInput = id;
        }
    }

    private void OnRefreshMembers(object sender, RoutedEventArgs e)
    {
        _vm.MemberFilter = MemberFilterBox.Text;
        _ = _vm.RefreshMembersAsync();
    }

    private void OnMemberSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MembersGrid.SelectedItem is MemberRowViewModel row)
            _vm.SelectMember(row);
    }

    private void OnToggleGm(object sender, RoutedEventArgs e) => _ = _vm.ToggleGmForSelectedAsync();

    private void OnGrantItem(object sender, RoutedEventArgs e)
    {
        if (GrantItemCombo.SelectedValue is string key)
            _vm.SetGrantItemSelection(key);
        _vm.GrantItemCount = GrantCountBox.Text;
        _ = _vm.GrantItemToSelectedAsync();
    }

    private void OnGrantAllItems(object sender, RoutedEventArgs e)
    {
        _vm.GrantAllCount = GrantAllCountBox.Text;
        _ = _vm.GrantAllItemsToSelectedAsync();
    }

    private void OnSetLevel(object sender, RoutedEventArgs e)
    {
        _vm.SetLevelValue = SetLevelBox.Text;
        _ = _vm.SetLevelForSelectedAsync();
    }

    private void OnSaveProfile(object sender, RoutedEventArgs e)
    {
        _vm.SetLevelValue = SetLevelBox.Text;
        _vm.EditNickName = EditNickBox.Text;
        _vm.EditCultivation = EditCultBox.Text;
        _vm.EditSpiritStones = EditStonesBox.Text;
        _vm.EditSpiritCrystals = EditCrystalBox.Text;
        _vm.EditBoundTianJing = EditBoundTjBox.Text;
        _vm.EditTianJing = EditTjBox.Text;
        _vm.EditRedName = EditRedBox.Text;
        _vm.EditMaxMap = EditMaxMapBox.Text;
        _vm.EditCurrentMap = EditCurMapBox.Text;
        _ = _vm.SaveProfileForSelectedAsync();
    }

    private void OnReloadConfig(object sender, RoutedEventArgs e) => _ = _vm.ReloadGameConfigAsync();

    private void OnRefreshConfigList(object sender, RoutedEventArgs e)
    {
        _vm.LoadConfigFileList();
        ConfigFileList.ItemsSource = _vm.ConfigFileOptions;
    }

    private void OnConfigFileSelected(object sender, SelectionChangedEventArgs e)
    {
        if (ConfigFileList.SelectedValue is string f)
        {
            _vm.SelectedConfigFile = f;
            _ = _vm.LoadSelectedConfigAsync();
        }
    }

    private void OnLoadConfig(object sender, RoutedEventArgs e)
    {
        _vm.SelectedConfigFile = ConfigFileList.SelectedValue as string ?? "";
        _ = _vm.LoadSelectedConfigAsync();
    }

    private void OnSaveConfig(object sender, RoutedEventArgs e) => _ = _vm.SaveSelectedConfigAsync();

    private void OnConfigApplyFilter(object sender, RoutedEventArgs e)
    {
        _vm.ConfigCollectionFilter = ConfigFilterBox.Text;
        _vm.ConfigApplyFilter();
    }

    private void OnConfigPrevPage(object sender, RoutedEventArgs e) => _vm.ConfigPrevPage();

    private void OnConfigNextPage(object sender, RoutedEventArgs e) => _vm.ConfigNextPage();

    private async void OnClearAllData(object sender, RoutedEventArgs e)
    {
        var first = MessageBox.Show(
            "将永久删除数据库内全部玩家、宗门、队伍、灵脉等游戏进度，且不可恢复。\n\n微信群绑定设置不会清除。\n\n确定要继续吗？",
            "清空所有数据",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (first != MessageBoxResult.Yes) return;

        var second = MessageBox.Show(
            "请再次确认：真的要清空全部游戏数据吗？",
            "最后确认",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (second != MessageBoxResult.Yes) return;

        var (ok, message) = await _vm.ClearAllGameDataAsync();
        MessageBox.Show(
            message,
            ok ? "清空完成" : "清空失败",
            MessageBoxButton.OK,
            ok ? MessageBoxImage.Information : MessageBoxImage.Error);
        RefreshShell();
    }

    protected override void OnClosed(EventArgs e)
    {
        _vm.StateChanged -= OnStateChanged;
        _vm.MembersUiChanged -= OnMembersUiChanged;
        _vm.ConfigStateChanged -= OnConfigStateChanged;
        _vm.LogTextUpdated -= OnLogTextUpdated;
        _vm.LogsCleared -= OnLogsCleared;
        _vm.Dispose();
        base.OnClosed(e);
    }
}
