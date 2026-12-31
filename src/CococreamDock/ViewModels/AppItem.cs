using System.Diagnostics;
using System.Windows.Media;
using CococreamDock.Interop;

namespace CococreamDock.ViewModels;

/// <summary>Một biểu tượng app trên dock: đã ghim, đang chạy, hoặc cả hai.</summary>
public sealed class AppItem : ObservableObject
{
    private bool _pinned;
    private IReadOnlyList<IntPtr> _windows = [];

    public AppItem(string key, string launchPath, bool pinned)
    {
        Key = key;
        LaunchPath = launchPath;
        _pinned = pinned;
        Name = DisplayName(launchPath);
        // Shortcut lấy icon của tệp đích để không dính mũi tên shortcut.
        Icon = ShellIcons.Get(launchPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(key) ? key : launchPath);
    }

    /// <summary>Đường dẫn .exe viết thường, dùng để khớp cửa sổ đang chạy.</summary>
    public string Key { get; }
    public string LaunchPath { get; }
    public string Name { get; }
    public ImageSource? Icon { get; }

    public bool IsPinned { get => _pinned; set => Set(ref _pinned, value); }

    /// <summary>Cửa sổ của app, theo thứ tự chồng (trên cùng trước).</summary>
    public IReadOnlyList<IntPtr> Windows
    {
        get => _windows;
        set
        {
            bool wasRunning = IsRunning;
            _windows = value;
            if (wasRunning != IsRunning) Raise(nameof(IsRunning));
        }
    }

    public bool IsRunning => _windows.Count > 0;

    private static string DisplayName(string path)
    {
        if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var desc = FileVersionInfo.GetVersionInfo(path).FileDescription;
                if (!string.IsNullOrWhiteSpace(desc)) return desc.Trim();
            }
            catch (FileNotFoundException) { }
        }
        return Path.GetFileNameWithoutExtension(path);
    }
}
