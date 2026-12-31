using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using CococreamDock.Core.Config;
using CococreamDock.Core.Scenery;
using CococreamDock.Interop;
using CococreamDock.Services;
using CococreamDock.ViewModels;
using static CococreamDock.Interop.Native;

namespace CococreamDock.Views;

public partial class DockWindow : Window
{
    private const double Band = 64, Gap = 4, BodyPad = 22;
    private const int WM_DISPLAYCHANGE = 0x007E, WM_DPICHANGED = 0x02E0, WM_SETTINGCHANGE = 0x001A, SPI_SETWORKAREA = 0x002F;
    private static readonly uint TaskbarCreated = RegisterWindowMessage("TaskbarCreated");
    private readonly DockConfig _config;
    private readonly Action _save;
    private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly PetLayer _pets;
    private AppBar? _appBar;
    private IntPtr _hwnd;

    public DockWindow(DockConfig config, Action save)
    {
        _config = config;
        _save = save;
        InitializeComponent();
        Dock = new DockViewModel(config, save);
        Widgets = new WidgetsViewModel(config);
        DataContext = this;
        _pets = new PetLayer(config, save) { Horizon = Band };
        Grid.SetRowSpan(_pets, 2);
        Root.Children.Add(_pets);
        _refresh.Tick += (_, _) => RefreshTick();
        SizeChanged += (_, _) => Place();
    }

    public DockViewModel Dock { get; }
    public WidgetsViewModel Widgets { get; }
    public event Action? SettingsRequested;
    public event Action? ExitRequested;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwnd = new WindowInteropHelper(this).Handle;
        // Không hiện trong Alt+Tab và không cướp focus khi bấm, để biết cửa sổ nào đang ở trước.
        SetWindowLongPtr(_hwnd, GWL_EXSTYLE, (IntPtr)(ExStyle(_hwnd) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));
        _appBar = new AppBar(_hwnd);
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);
    }

    public void Start()
    {
        Dock.SeedDefaults();
        ApplyConfig();
        Show();
        Dock.Refresh();
        Widgets.Start();
        _refresh.Start();
    }

    /// <summary>Áp dụng lại toàn bộ cấu hình: theme, cỡ icon, tiện ích, thú, taskbar.</summary>
    public void ApplyConfig()
    {
        var theme = ThemeCatalog.Find(_config.Theme);
        Scenery.Theme = theme;
        Scenery.BandHeight = Band;
        Scenery.Animate = _pets.Animate = _config.Animations;
        Resources["PanelBrush"] = ThemeBrushes.Solid(theme.Panel);
        Resources["InkBrush"] = ThemeBrushes.Solid(theme.Ink);
        double icon = Math.Clamp(_config.IconSize, 32, 64);
        Resources["IconSize"] = icon;
        Resources["WidgetHeight"] = icon + 4;
        BandRow.Height = new GridLength(Band);
        BodyRow.Height = new GridLength(icon + BodyPad);
        Height = Band + icon + BodyPad;
        Widgets.ConfigChanged();
        _pets.Sync();
        if (_config.HideTaskbar) TaskbarHider.Hide(_config, _save);
        else TaskbarHider.Restore(_config, _save);
        Place();
    }

    /// <summary>Căn giữa cạnh dưới màn hình chính; chừa chỗ cho thân dock nếu đang ẩn taskbar.</summary>
    private void Place()
    {
        if (_hwnd == IntPtr.Zero) return;
        double bottom;
        if (_config.HideTaskbar)
        {
            bottom = SystemParameters.PrimaryScreenHeight;
            var dpi = VisualTreeHelper.GetDpi(this);
            if (_config.ReserveSpace) _appBar?.Reserve((int)Math.Ceiling((BodyRow.Height.Value + Gap) * dpi.DpiScaleY));
            else _appBar?.Release();
        }
        else
        {
            _appBar?.Release();
            bottom = SystemParameters.WorkArea.Bottom;
        }
        Left = Math.Round((SystemParameters.PrimaryScreenWidth - ActualWidth) / 2);
        Top = Math.Round(bottom - Height - Gap);
    }

    private void RefreshTick()
    {
        Dock.Refresh();
        if (_config.HideTaskbar) TaskbarHider.KeepHidden();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_appBar != null && msg == (int)_appBar.CallbackMessage)
        {
            // App toàn màn hình (phim, game) thì nhường chỗ.
            if (_appBar.HandleCallback(wParam, lParam) is bool fullscreen) Visibility = fullscreen ? Visibility.Hidden : Visibility.Visible;
            handled = true;
        }
        else if (msg == (int)TaskbarCreated)
        {
            // Explorer vừa khởi động lại: ẩn taskbar mới và đăng ký lại appbar.
            _appBar?.Forget();
            Dispatcher.BeginInvoke(ApplyConfig, DispatcherPriority.Background);
        }
        else if (msg is WM_DISPLAYCHANGE or WM_DPICHANGED || (msg == WM_SETTINGCHANGE && wParam == SPI_SETWORKAREA && !_config.HideTaskbar))
        {
            // Đổi vùng làm việc chỉ cần xử lý khi taskbar đang hiện; lúc ẩn thì chính appbar của dock gây ra sự kiện này.
            Dispatcher.BeginInvoke(Place, DispatcherPriority.Background);
        }
        return IntPtr.Zero;
    }

    protected override void OnClosed(EventArgs e)
    {
        _refresh.Stop();
        Scenery.Animate = _pets.Animate = false;
        _appBar?.Dispose();
        base.OnClosed(e);
    }
}
