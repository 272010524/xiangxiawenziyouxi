using System.Windows;
using Xiuxian.Desktop.ViewModels;

namespace Xiuxian.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly Action _statusHandler;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        _statusHandler = () => Dispatcher.Invoke(RefreshStatus);
        _vm.StatusUpdated += _statusHandler;
        LogGrid.ItemsSource = _vm.LogLines;
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        StatusText.Text = _vm.ConnectionStatusText;
        CallbackUrlText.Text = _vm.CallbackUrl;
        HookApiText.Text = _vm.HookApiUrl;
        LastCallbackText.Text = _vm.LastCallbackText;
    }

    private void OnCopyInject(object sender, RoutedEventArgs e) => _vm.CopyInjectCommand();

    private void OnClearLogs(object sender, RoutedEventArgs e) => _vm.ClearLogs();

    protected override void OnClosed(EventArgs e)
    {
        _vm.StatusUpdated -= _statusHandler;
        _vm.Dispose();
        base.OnClosed(e);
    }
}
