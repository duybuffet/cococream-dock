using Forms = System.Windows.Forms;

namespace CococreamDock.Services;

/// <summary>Biểu tượng ở khay hệ thống (thấy được khi taskbar đang hiện). Khi taskbar ẩn thì bấm chuột phải vào dock.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon(Action settings, Action quit)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Cài đặt…", null, (_, _) => settings());
        menu.Items.Add("Thoát", null, (_, _) => quit());
        _icon = new Forms.NotifyIcon { Text = "Cococream Dock", Icon = LoadIcon(), ContextMenuStrip = menu, Visible = true };
        _icon.DoubleClick += (_, _) => settings();
    }

    private static System.Drawing.Icon LoadIcon()
    {
        try
        {
            if (Environment.ProcessPath is { } exe && System.Drawing.Icon.ExtractAssociatedIcon(exe) is { } icon) return icon;
        }
        catch (ArgumentException) { }
        return System.Drawing.SystemIcons.Application;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
