using CococreamDock.Core.Config;
using static CococreamDock.Interop.Native;

namespace CococreamDock.Services;

/// <summary>
/// Ẩn taskbar Windows (bật tự ẩn rồi giấu hẳn cửa sổ taskbar) và trả lại đúng trạng thái cũ.
/// Trạng thái gốc được lưu vào config trước khi ẩn, nên app văng vẫn khôi phục được ở lần mở sau
/// hoặc bằng lệnh <c>CococreamDock.exe --restore-taskbar</c>.
/// </summary>
internal static class TaskbarHider
{
    public static void Hide(DockConfig config, Action save)
    {
        if (!config.TaskbarHiddenByUs)
        {
            config.TaskbarWasAutoHide = IsAutoHide();
            config.TaskbarHiddenByUs = true;
            save();
        }
        SetAutoHide(true);
        foreach (var h in Trays()) ShowWindow(h, SW_HIDE);
    }

    /// <summary>Chỉ làm gì khi chính app đã ẩn taskbar, để không đụng tới thiết lập riêng của người dùng.</summary>
    public static void Restore(DockConfig config, Action save)
    {
        if (!config.TaskbarHiddenByUs) return;
        foreach (var h in Trays()) ShowWindow(h, SW_SHOWNA);
        SetAutoHide(config.TaskbarWasAutoHide);
        config.TaskbarHiddenByUs = false;
        save();
    }

    /// <summary>Explorer khởi động lại hoặc phím Windows có thể làm taskbar hiện lại.</summary>
    public static void KeepHidden()
    {
        foreach (var h in Trays())
            if (IsWindowVisible(h)) ShowWindow(h, SW_HIDE);
    }

    private static IEnumerable<IntPtr> Trays()
    {
        var main = FindWindow("Shell_TrayWnd", null);
        if (main != IntPtr.Zero) yield return main;
        var h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) yield return h;
    }

    private static bool IsAutoHide()
    {
        var d = APPBARDATA.Create();
        return (SHAppBarMessage(ABM_GETSTATE, ref d) & ABS_AUTOHIDE) != 0;
    }

    private static void SetAutoHide(bool on)
    {
        var d = APPBARDATA.Create(FindWindow("Shell_TrayWnd", null));
        d.lParam = (IntPtr)(on ? ABS_AUTOHIDE : ABS_ALWAYSONTOP);
        SHAppBarMessage(ABM_SETSTATE, ref d);
    }
}
