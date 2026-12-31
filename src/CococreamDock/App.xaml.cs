using System.Windows;
using CococreamDock.Core.Config;
using CococreamDock.Core.Pets;
using CococreamDock.Services;
using CococreamDock.Views;

namespace CococreamDock;

public partial class App : Application
{
    private readonly ConfigStore _store = new(ConfigStore.DefaultDirectory);
    private DockConfig _config = new();
    private Mutex? _single;
    private DockWindow? _dock;
    private SettingsWindow? _settings;
    private TrayIcon? _tray;
    private bool _cleanedUp;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _config = _store.Load();

        // Lệnh cứu hộ: trả taskbar về như cũ rồi thoát.
        if (e.Args.Contains("--restore-taskbar", StringComparer.OrdinalIgnoreCase))
        {
            TaskbarHider.Restore(_config, Save);
            Shutdown();
            return;
        }

        _single = new Mutex(true, "CococreamDock.SingleInstance", out bool first);
        if (!first) { Shutdown(); return; }

        DispatcherUnhandledException += (_, ex) => { Log.Error("Lỗi giao diện", ex.Exception); ex.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => { Log.Error("Lỗi nghiêm trọng", ex.ExceptionObject as Exception); Cleanup(); };
        TaskScheduler.UnobservedTaskException += (_, ex) => { Log.Error("Lỗi tác vụ nền", ex.Exception); ex.SetObserved(); };

        if (!_config.FirstRunDone && _config.Pets.Count == 0) _config.Pets.Add(PetCare.Adopt(PetKinds.All[0]));

        _dock = new DockWindow(_config, Save);
        _dock.SettingsRequested += OpenSettings;
        _dock.ExitRequested += Quit;
        _tray = new TrayIcon(OpenSettings, Quit);
        _dock.Start();
        Log.Info("Đã mở Cococream Dock");
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        Cleanup();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Cleanup();
        _single?.Dispose();
        base.OnExit(e);
    }

    private void OpenSettings()
    {
        if (_settings is { IsLoaded: true }) { _settings.Activate(); return; }
        _settings = new SettingsWindow(_config, Save, () => _dock?.ApplyConfig(), Quit);
        _settings.Closed += (_, _) => _settings = null;
        _settings.Show();
        _settings.Activate();
    }

    private void Quit()
    {
        Cleanup();
        Shutdown();
    }

    /// <summary>Đóng dock, trả taskbar, lưu cấu hình. Gọi nhiều lần cũng chỉ chạy một lần.</summary>
    private void Cleanup()
    {
        if (_cleanedUp) return;
        _cleanedUp = true;
        try
        {
            _settings?.Close();
            _dock?.Close();
        }
        catch (InvalidOperationException) { }   // đang trong lúc Windows tắt máy
        TaskbarHider.Restore(_config, Save);
        _tray?.Dispose();
        Save();
    }

    private void Save()
    {
        try { _store.Save(_config); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("Lưu cấu hình", e); }
    }
}
