using System.Windows;
using Xiuxian.Desktop.Hosting;
using Xiuxian.Desktop.ViewModels;

namespace Xiuxian.Desktop;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "Global\\Xiuxian.Desktop.SingleInstance";
    private static Mutex? _singleInstanceMutex;
    private ApplicationHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "仙途修真已在运行。\n\n请勿重复启动多个 Xiuxian.exe（会占用 5000 端口）。\n请在任务栏或任务管理器中切换到已有窗口。",
                "仙途修真",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

        _host = new ApplicationHost();
        try
        {
            await _host.StartAsync();
            var vm = new MainViewModel(_host, Dispatcher);
            await vm.InitializeAsync();
            var ver = typeof(App).Assembly.GetName().Version;
            var win = new MainWindow(vm);
            win.Title = $"仙途修真 v{ver?.Major}.{ver?.Minor}.{ver?.Build} · 游戏后台";
            MainWindow = win;
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            var detail = ex;
            while (detail.InnerException is not null)
                detail = detail.InnerException;
            MessageBox.Show(
                $"启动失败：{ex.Message}\n\n{detail.GetType().Name}: {detail.Message}",
                "仙途修真",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
            await _host.DisposeAsync();
        base.OnExit(e);
    }
}
