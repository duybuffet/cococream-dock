using static CococreamDock.Interop.Native;

namespace CococreamDock.Services;

internal sealed record AppWindow(IntPtr Handle, string Title, string ExePath);

/// <summary>Liệt kê cửa sổ ứng dụng giống taskbar: hiện, không có chủ, không phải tool window, không bị ẩn (cloaked).</summary>
internal static class WindowTracker
{
    private static readonly Dictionary<uint, string?> PathCache = [];
    private static readonly string FrameHost = "applicationframehost.exe";

    public static List<AppWindow> Snapshot(IntPtr self)
    {
        var list = new List<AppWindow>();
        EnumWindows((h, _) =>
        {
            if (h != self && IsAppWindow(h) && Describe(h) is { } w) list.Add(w);
            return true;
        }, IntPtr.Zero);
        if (PathCache.Count > 500) PathCache.Clear();
        return list;
    }

    private static bool IsAppWindow(IntPtr h)
    {
        if (!IsWindowVisible(h)) return false;
        long ex = ExStyle(h);
        if ((ex & WS_EX_TOOLWINDOW) != 0 && (ex & WS_EX_APPWINDOW) == 0) return false;
        if (GetWindow(h, GW_OWNER) != IntPtr.Zero && (ex & WS_EX_APPWINDOW) == 0) return false;
        if (DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        return GetWindowTextLength(h) > 0;
    }

    private static AppWindow? Describe(IntPtr h)
    {
        GetWindowThreadProcessId(h, out uint pid);
        var path = PathOf(pid);
        if (path == null) return null;
        // App Store (UWP) nằm trong ApplicationFrameHost: lấy tiến trình thật ở cửa sổ con.
        if (Path.GetFileName(path).Equals(FrameHost, StringComparison.OrdinalIgnoreCase))
        {
            string? inner = null;
            EnumChildWindows(h, (c, _) =>
            {
                GetWindowThreadProcessId(c, out uint cpid);
                if (cpid != pid && PathOf(cpid) is { } p) { inner = p; return false; }
                return true;
            }, IntPtr.Zero);
            if (inner == null) return null;
            path = inner;
        }
        return new AppWindow(h, WindowTitle(h), path);
    }

    private static string? PathOf(uint pid)
    {
        if (!PathCache.TryGetValue(pid, out var p)) PathCache[pid] = p = ProcessPath(pid);
        return p;
    }
}
