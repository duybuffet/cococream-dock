using System.Diagnostics;
using System.Runtime.InteropServices;
using static CococreamDock.Interop.Native;

namespace CococreamDock.Services;

internal static class AppActions
{
    public static void Launch(string path, string? args = null)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, Arguments = args ?? "" }); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Log.Error($"Không mở được {path}", e);
        }
    }

    public static void OpenRecycleBin() => Launch("explorer.exe", "shell:RecycleBinFolder");

    public static void Activate(IntPtr h)
    {
        if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
        if (SetForegroundWindow(h)) return;
        // Windows chỉ cho đưa cửa sổ lên trước khi tiến trình vừa nhận phím; nhấn nhả Alt ảo để được phép.
        keybd_event(VK_MENU, 0, 0, UIntPtr.Zero);
        SetForegroundWindow(h);
        keybd_event(VK_MENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    public static void Minimize(IntPtr h) => ShowWindow(h, SW_MINIMIZE);

    public static void Close(IntPtr h) => PostMessage(h, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

    /// <summary>Đích của shortcut .lnk (để khớp với tiến trình đang chạy); null nếu không đọc được.</summary>
    public static string? ShortcutTarget(string lnk)
    {
        if (!lnk.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return null;
        object? shell = null;
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return null;
            shell = Activator.CreateInstance(type);
            dynamic s = shell!;
            string target = s.CreateShortcut(lnk).TargetPath;
            return string.IsNullOrWhiteSpace(target) ? null : target;
        }
        catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or ArgumentException) { return null; }
        finally { if (shell != null) Marshal.ReleaseComObject(shell); }
    }
}
