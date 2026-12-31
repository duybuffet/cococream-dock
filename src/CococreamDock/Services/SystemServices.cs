using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using static CococreamDock.Interop.Native;

namespace CococreamDock.Services;

/// <summary>CPU tính từ chênh lệch thời gian bận/rảnh giữa hai lần đọc; RAM là phần trăm đang dùng.</summary>
internal sealed class SystemStats
{
    private long _idle, _total;

    public (int Cpu, int Ram) Read()
    {
        int cpu = 0;
        if (GetSystemTimes(out long idle, out long kernel, out long user))
        {
            long total = kernel + user, dIdle = idle - _idle, dTotal = total - _total;
            if (_total != 0 && dTotal > 0) cpu = (int)Math.Round(100.0 * (dTotal - dIdle) / dTotal);
            _idle = idle; _total = total;
        }
        var mem = new MEMORYSTATUSEX { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MEMORYSTATUSEX>() };
        int ram = GlobalMemoryStatusEx(ref mem) ? (int)mem.dwMemoryLoad : 0;
        return (Math.Clamp(cpu, 0, 100), ram);
    }
}

/// <summary>Mở cùng Windows qua khoá Run của người dùng hiện tại (không cần quyền admin).</summary>
internal static class StartupRegistry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "CococreamDock";

    public static bool IsEnabled()
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey);
        return k?.GetValue(Name) is string;
    }

    public static void Set(bool on)
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on && Environment.ProcessPath is { } exe) k.SetValue(Name, $"\"{exe}\"");
        else k.DeleteValue(Name, throwOnMissingValue: false);
    }
}

/// <summary>Hình Fluent Emoji nhúng trong app, nạp một lần rồi dùng lại.</summary>
internal static class Sprites
{
    private static readonly Dictionary<string, BitmapImage?> Cache = [];

    public static ImageSource? Get(string name)
    {
        if (Cache.TryGetValue(name, out var hit)) return hit;
        BitmapImage? img = null;
        try
        {
            img = new BitmapImage();
            img.BeginInit();
            img.UriSource = new Uri($"pack://application:,,,/Assets/fluent/{name}.png");
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            img.Freeze();
        }
        catch (IOException e) { Log.Error($"Thiếu hình {name}", e); img = null; }
        Cache[name] = img;
        return img;
    }
}
