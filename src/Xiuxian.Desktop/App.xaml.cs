using System.Windows;
using Xiuxian.Desktop.Hosting;
using Xiuxian.Desktop.ViewModels;

namespace Xiuxian.Desktop;

public partial class App : Application
{
    private ApplicationHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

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
            MessageBox.Show($"启动失败：{ex.Message}", "仙途修真", MessageBoxButton.OK, MessageBoxImage.Error);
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
