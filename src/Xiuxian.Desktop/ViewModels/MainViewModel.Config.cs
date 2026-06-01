using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Desktop.Config;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    public string SelectedConfigFile { get; set; } = "";
    public string ConfigStatusText { get; private set; } = "选择左侧配置文件进行编辑";
    public string ConfigCollectionFilter { get; set; } = "";
    public int ConfigCollectionPage { get; private set; }

    public ObservableCollection<ConfigFileListItem> ConfigFileOptions { get; } = new();
    public ObservableCollection<ConfigFormFieldRow> ConfigFormFields { get; private set; } = new();

    private object? _configModel;
    private CancellationTokenSource? _configLoadCts;
    private readonly ConfigFormLoadCache _configFormCache = new();
    private int _configLoadGeneration;

    private void NotifyConfigUi()
    {
        _dispatcher.Invoke(() => ConfigStateChanged?.Invoke());
    }

    public void LoadConfigFileList()
    {
        var sp = _host.Services;
        if (sp is null) return;
        using var scope = sp.CreateScope();
        var editor = scope.ServiceProvider.GetRequiredService<IGameConfigTypedEditorService>();
        var files = editor.ListConfigFiles();
        _dispatcher.Invoke(() =>
        {
            ConfigFileOptions.Clear();
            foreach (var f in files)
                ConfigFileOptions.Add(f);
            ConfigStatusText = $"共 {files.Count} 个玩法配置文件";
            NotifyConfigUi();
        });
    }

    public void ConfigNextPage()
    {
        ConfigCollectionPage++;
        RebuildConfigFormFromModel();
    }

    public void ConfigPrevPage()
    {
        if (ConfigCollectionPage > 0)
            ConfigCollectionPage--;
        RebuildConfigFormFromModel();
    }

    public void ConfigApplyFilter()
    {
        ConfigCollectionPage = 0;
        RebuildConfigFormFromModel();
    }

    public async Task LoadSelectedConfigAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedConfigFile))
        {
            ConfigStatusText = "请先选择文件";
            ClearConfigForm();
            NotifyConfigUi();
            return;
        }

        var sp = _host.Services;
        if (sp is null) return;

        _configLoadCts?.Cancel();
        _configLoadCts?.Dispose();
        _configLoadCts = new CancellationTokenSource();
        var ct = _configLoadCts.Token;
        var generation = Interlocked.Increment(ref _configLoadGeneration);
        var fileName = SelectedConfigFile;
        ConfigCollectionPage = 0;

        _dispatcher.Invoke(() =>
        {
            ConfigStatusText = "加载中…";
            NotifyConfigUi();
        });

        try
        {
            await using var scope = sp.CreateAsyncScope();
            var typed = scope.ServiceProvider.GetRequiredService<IGameConfigTypedEditorService>();
            if (!typed.TryGetModelType(fileName, out _))
            {
                if (generation != _configLoadGeneration || ct.IsCancellationRequested) return;
                _dispatcher.Invoke(() =>
                {
                    var dn = ConfigFileOptions.FirstOrDefault(x => x.FileName == fileName)?.DisplayName ?? fileName;
                    ConfigStatusText = $"「{dn}」尚未注册可视化编辑，请联系开发补充类型映射";
                    ClearConfigForm();
                    NotifyConfigUi();
                });
                return;
            }

            var (ok, model, msg) = await typed.LoadModelAsync(fileName, ct);
            if (generation != _configLoadGeneration || ct.IsCancellationRequested) return;

            if (!ok || model is null)
            {
                _dispatcher.Invoke(() =>
                {
                    ConfigStatusText = msg;
                    ClearConfigForm();
                    NotifyConfigUi();
                });
                return;
            }

            _dispatcher.Invoke(() =>
            {
                _configModel = model;
                RebuildConfigFormFromModel();
                var displayName = ConfigFileOptions.FirstOrDefault(x => x.FileName == fileName)?.DisplayName ?? fileName;
                ConfigStatusText = $"已加载：{displayName}";
                NotifyConfigUi();
            });
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (generation != _configLoadGeneration) return;
            _dispatcher.Invoke(() =>
            {
                ConfigStatusText = $"加载失败：{ex.Message}";
                ClearConfigForm();
                NotifyConfigUi();
            });
        }
    }

    public async Task SaveSelectedConfigAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedConfigFile) || _configModel is null)
        {
            ConfigStatusText = "无可保存内容";
            NotifyConfigUi();
            return;
        }

        var (applyOk, applyErr) = ConfigFormReflectionBuilder.ApplyFields(_configModel, ConfigFormFields);
        if (!applyOk)
        {
            ConfigStatusText = applyErr ?? "字段校验失败";
            NotifyConfigUi();
            return;
        }

        var sp = _host.Services;
        if (sp is null) return;
        await using var scope = sp.CreateAsyncScope();
        var typed = scope.ServiceProvider.GetRequiredService<IGameConfigTypedEditorService>();
        var (ok, msg) = await typed.SaveModelAsync(SelectedConfigFile, _configModel);
        if (ok)
        {
            _configFormCache.Invalidate(SelectedConfigFile);
            var store = scope.ServiceProvider.GetRequiredService<GameConfigStore>();
            await store.ReloadAsync();
        }

        _dispatcher.Invoke(() =>
        {
            ConfigStatusText = msg;
            NotifyConfigUi();
        });
    }

    public async Task ReloadGameConfigAsync()
    {
        var sp = _host.Services;
        if (sp is null)
        {
            ConfigStatusText = "服务未就绪";
            NotifyConfigUi();
            return;
        }
        await using var scope = sp.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<GameConfigStore>();
        await store.ReloadAsync();
        ConfigStatusText = $"已热重载全部玩法 JSON · {DateTime.Now:HH:mm:ss}";
        NotifyConfigUi();
    }

    private ConfigFormBuildOptions CreateBuildOptions() => new()
    {
        CollectionPage = ConfigCollectionPage,
        CollectionPageSize = 15,
        CollectionFilter = string.IsNullOrWhiteSpace(ConfigCollectionFilter) ? null : ConfigCollectionFilter.Trim()
    };

    private void RebuildConfigFormFromModel()
    {
        if (_configModel is null)
        {
            ClearConfigForm();
            return;
        }

        try
        {
            var rows = ConfigFormReflectionBuilder.BuildFields(_configModel, CreateBuildOptions());
            ApplyFormRows(rows);
            var fieldCount = rows.Count(r => !r.IsSectionHeader);
            var pageHint = ConfigCollectionPage > 0 || !string.IsNullOrWhiteSpace(ConfigCollectionFilter)
                ? $" · 列表第 {ConfigCollectionPage + 1} 页"
                : "";
            ConfigStatusText = ConfigStatusText.Contains("已加载", StringComparison.Ordinal)
                ? ConfigStatusText.Split('（')[0] + $"（{fieldCount} 个字段{pageHint}）"
                : ConfigStatusText;
        }
        catch (Exception ex)
        {
            ConfigStatusText = $"生成表单失败：{ex.Message}";
            _configModel = null;
            ClearConfigForm();
        }
    }

    private void ApplyFormRows(IReadOnlyList<ConfigFormFieldRow> rows) =>
        ConfigFormFields = new ObservableCollection<ConfigFormFieldRow>(rows);

    private void ClearConfigForm()
    {
        _configModel = null;
        ConfigFormFields = new ObservableCollection<ConfigFormFieldRow>();
    }
}
