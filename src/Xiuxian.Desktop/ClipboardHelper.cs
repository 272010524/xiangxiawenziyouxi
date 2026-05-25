using System.Runtime.InteropServices;
using System.Windows;

namespace Xiuxian.Desktop;

internal static class ClipboardHelper
{
    /// <summary>在 UI 线程复制文本，不在 UI 线程阻塞 Sleep，避免假死。</summary>
    public static bool TrySetText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
            return false;

        if (!dispatcher.CheckAccess())
        {
            return dispatcher.Invoke(() => TrySetTextCore(text));
        }

        return TrySetTextCore(text);
    }

    private static bool TrySetTextCore(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (COMException)
        {
            try
            {
                Clipboard.Clear();
                Clipboard.SetText(text);
                return true;
            }
            catch
            {
                return false;
            }
        }
        catch
        {
            return false;
        }
    }
}
