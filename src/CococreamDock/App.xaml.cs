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
    private bool _cleanedUp, _started;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        bool rescue = e.Args.Contains("--restore-taskbar", StringComparer.OrdinalIgnoreCase);

        // Bản thứ hai thoát ngay, không đụng tới cấu hình và taskbar mà bản đang chạy giữ.
        _single = new Mutex(true, "CococreamDock.SingleInstance", out bool first);
        if (!first && !rescue) { _cleanedUp = true; Shutdown(); return; }

        _config = _store.Load();
        if (rescue)
        {
            // Lệnh cứu hộ: trả taskbar về như cũ rồi thoát.
            TaskbarHider.Restore(_config, Save);
            _cleanedUp = true;
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, ex) =>
        {
            Log.Error("Lỗi giao diện", ex.Exception);
            ex.Handled = true;
            if (!_started) Quit();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => { Log.Error("Lỗi nghiêm trọng", ex.ExceptionObject as Exception); Cleanup(); };
        TaskScheduler.UnobservedTaskException += (_, ex) => { Log.Error("Lỗi tác vụ nền", ex.Exception); ex.SetObserved(); };

        try
        {
            if (!_config.FirstRunDone && _config.Pets.Count == 0) _config.Pets.Add(PetCare.Adopt(PetKinds.All[0]));
            _dock = new DockWindow(_config, Save);
            _dock.SettingsRequested += OpenSettings;
            _dock.ExitRequested += Quit;
            _tray = new TrayIcon(OpenSettings, Quit);
            _dock.Start();
            _started = true;
            Log.Info("Đã mở Cococream Dock");
        }
        catch (Exception ex)
        {
            // Không để lại tiến trình chạy ngầm không cửa sổ và taskbar bị ẩn.
            Log.Error("Không mở được dock", ex);
            Cleanup();
            Shutdown(1);
        }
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
        // Trả taskbar trước tiên: bước này không được phép bị bỏ qua dù phần sau lỗi.
        try { TaskbarHider.Restore(_config, Save); }
        catch (Exception e) { Log.Error("Trả taskbar", e); }
        try
        {
            _settings?.Close();
            _dock?.Close();
            _tray?.Dispose();
        }
        catch (Exception e) { Log.Error("Đóng cửa sổ", e); }   // có thể bị gọi từ luồng khác khi app văng
        Save();
    }

    private void Save()
    {
        try { _store.Save(_config); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("Lưu cấu hình", e); }
    }
}
