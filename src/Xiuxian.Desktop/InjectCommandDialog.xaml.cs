using System.Windows;

namespace Xiuxian.Desktop;

public partial class InjectCommandDialog : Window
{
    public InjectCommandDialog(string command, Window? owner)
    {
        InitializeComponent();
        if (owner is not null)
            Owner = owner;
        CommandBox.Text = command;
        Loaded += (_, _) =>
        {
            CommandBox.Focus();
            CommandBox.SelectAll();
        };
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        var ok = ClipboardHelper.TrySetText(CommandBox.Text);
        MessageBox.Show(
            ok ? "已复制到剪贴板。" : "复制仍失败，请用 Ctrl+C 手动复制。",
            "复制 Inject",
            MessageBoxButton.OK,
            ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
