using System.Collections.ObjectModel;
using CococreamDock.Core.Config;
using CococreamDock.Services;
using static CococreamDock.Interop.Native;

namespace CococreamDock.ViewModels;

public sealed class DockViewModel(DockConfig config, Action save)
{
    private readonly Dictionary<string, string> _targets = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<AppItem> Apps { get; } = [];

    /// <summary>Ghim vài app có sẵn của Windows ở lần chạy đầu.</summary>
    public void SeedDefaults()
    {
        if (config.FirstRunDone) return;
        var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string[] candidates =
        [
            Path.Combine(win, "explorer.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(win, @"System32\notepad.exe"),
        ];
        config.Pinned.AddRange(candidates.Where(File.Exists));
        config.FirstRunDone = true;
        save();
    }

    /// <summary>Đồng bộ danh sách với các cửa sổ đang mở. Gọi mỗi giây.</summary>
    public void Refresh(IntPtr self)
    {
        var running = WindowTracker.Snapshot(self).GroupBy(w => w.ExePath.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => (Path: g.First().ExePath, Windows: g.Select(w => w.Handle).ToList()));

        var wanted = new List<(string Key, string Launch, bool Pinned)>();
        var keys = new HashSet<string>();
        foreach (var p in config.Pinned) if (keys.Add(KeyOf(p))) wanted.Add((KeyOf(p), p, true));
        // App đang chạy chưa ghim: giữ thứ tự cũ, app mới thêm vào cuối.
        foreach (var a in Apps.Where(a => !a.IsPinned && running.ContainsKey(a.Key) && keys.Add(a.Key))) wanted.Add((a.Key, a.LaunchPath, false));
        foreach (var (key, info) in running) if (keys.Add(key)) wanted.Add((key, info.Path, false));

        for (int i = 0; i < wanted.Count; i++)
        {
            var (key, launch, pinned) = wanted[i];
            int at = IndexOf(key, i);
            AppItem item;
            if (at < 0) Apps.Insert(i, item = new AppItem(key, launch, pinned));
            else { if (at != i) Apps.Move(at, i); item = Apps[i]; }
            item.IsPinned = pinned;
            item.Windows = running.TryGetValue(key, out var r) ? r.Windows : [];
        }
        while (Apps.Count > wanted.Count) Apps.RemoveAt(Apps.Count - 1);
    }

    /// <summary>Chưa chạy thì mở; đang ở trước thì thu nhỏ (hoặc chuyển cửa sổ kế); không thì đưa lên trước.</summary>
    public void Click(AppItem item)
    {
        var windows = item.Windows.Where(IsWindow).ToList();
        if (windows.Count == 0) { AppActions.Launch(item.LaunchPath); return; }
        int fg = windows.IndexOf(GetForegroundWindow());
        if (fg < 0) AppActions.Activate(windows[0]);
        else if (windows.Count > 1) AppActions.Activate(windows[^1]);
        else AppActions.Minimize(windows[0]);
    }

    public void NewWindow(AppItem item) => AppActions.Launch(item.LaunchPath);

    public void CloseAll(AppItem item) { foreach (var h in item.Windows) AppActions.Close(h); }

    public void TogglePin(AppItem item)
    {
        if (item.IsPinned) config.Pinned.RemoveAll(p => KeyOf(p) == item.Key);
        else config.Pinned.Add(item.LaunchPath);
        save();
    }

    public void Move(AppItem item, int delta)
    {
        int i = config.Pinned.FindIndex(p => KeyOf(p) == item.Key), j = i + delta;
        if (i < 0 || j < 0 || j >= config.Pinned.Count) return;
        (config.Pinned[i], config.Pinned[j]) = (config.Pinned[j], config.Pinned[i]);
        save();
    }

    /// <summary>Ghim tệp kéo thả vào dock (.exe hoặc .lnk).</summary>
    public bool PinPath(string path)
    {
        var ext = Path.GetExtension(path);
        if (!ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase)) return false;
        if (config.Pinned.Any(p => KeyOf(p) == KeyOf(path))) return false;
        config.Pinned.Add(path);
        save();
        return true;
    }

    private string KeyOf(string path)
    {
        if (!_targets.TryGetValue(path, out var key))
            _targets[path] = key = (AppActions.ShortcutTarget(path) ?? path).ToLowerInvariant();
        return key;
    }

    private int IndexOf(string key, int from)
    {
        for (int i = from; i < Apps.Count; i++) if (Apps[i].Key == key) return i;
        return -1;
    }
}
