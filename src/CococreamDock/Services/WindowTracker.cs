using static CococreamDock.Interop.Native;

namespace CococreamDock.Services;

internal sealed record AppWindow(IntPtr Handle, string Title, string ExePath);

/// <summary>Liệt kê cửa sổ ứng dụng giống taskbar: hiện, không có chủ, không phải tool window, không bị ẩn (cloaked).</summary>
internal static class WindowTracker
{
    private const string FrameHost = "applicationframehost.exe";
    private static readonly uint Self = (uint)Environment.ProcessId;
    /// <summary>Desktop (Progman, WorkerW) cũng là cửa sổ hiện của explorer.exe nhưng không phải cửa sổ app.</summary>
    private static readonly HashSet<string> ShellClasses = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    public static List<AppWindow> Snapshot()
    {
        // Chỉ nhớ đường dẫn trong một lần quét: pid có thể bị tiến trình khác dùng lại.
        var paths = new Dictionary<uint, string?>();
        var list = new List<AppWindow>();
        EnumWindows((h, _) =>
        {
            if (IsAppWindow(h) && Describe(h, paths) is { } w) list.Add(w);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    private static bool IsAppWindow(IntPtr h)
    {
        if (!IsWindowVisible(h)) return false;
        long ex = ExStyle(h);
        if ((ex & WS_EX_TOOLWINDOW) != 0 && (ex & WS_EX_APPWINDOW) == 0) return false;
        if (GetWindow(h, GW_OWNER) != IntPtr.Zero && (ex & WS_EX_APPWINDOW) == 0) return false;
        if (DwmGetWindowAttribute(h, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
        return GetWindowTextLength(h) > 0 && !ShellClasses.Contains(ClassName(h));
    }

    private static AppWindow? Describe(IntPtr h, Dictionary<uint, string?> paths)
    {
        GetWindowThreadProcessId(h, out uint pid);
        if (pid == Self) return null;
        var path = PathOf(pid, paths);
        if (path == null) return null;
        // App Store (UWP) nằm trong ApplicationFrameHost: lấy tiến trình thật ở cửa sổ con.
        if (Path.GetFileName(path).Equals(FrameHost, StringComparison.OrdinalIgnoreCase))
        {
            string? inner = null;
            EnumChildWindows(h, (c, _) =>
            {
                GetWindowThreadProcessId(c, out uint cpid);
                if (cpid != pid && PathOf(cpid, paths) is { } p) { inner = p; return false; }
                return true;
            }, IntPtr.Zero);
            if (inner == null) return null;
            path = inner;
        }
        return new AppWindow(h, WindowTitle(h), path);
    }

    private static string? PathOf(uint pid, Dictionary<uint, string?> paths)
    {
        if (!paths.TryGetValue(pid, out var p)) paths[pid] = p = ProcessPath(pid);
        return p;
    }
}
