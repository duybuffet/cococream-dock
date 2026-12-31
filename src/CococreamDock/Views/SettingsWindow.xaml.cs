using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CococreamDock.Core.Config;
using CococreamDock.Core.Scenery;
using CococreamDock.Core.Weather;
using CococreamDock.Services;

namespace CococreamDock.Views;

/// <summary>Mọi thay đổi áp dụng ngay: lưu cấu hình rồi gọi <c>applied</c> để dock vẽ lại.</summary>
public partial class SettingsWindow : Window
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly DockConfig _config;
    private readonly Action _save, _applied;
    private readonly DispatcherTimer _iconDebounce = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private bool _loading = true;

    public SettingsWindow(DockConfig config, Action save, Action applied, Action quit)
    {
        _config = config;
        _save = save;
        _applied = applied;
        InitializeComponent();
        BuildThemes();
        BuildPets();

        IconSize.Value = config.IconSize;
        Animations.IsChecked = config.Animations;
        ShowMedia.IsChecked = config.ShowMedia;
        ShowClock.IsChecked = config.ShowClock;
        ShowWeather.IsChecked = config.ShowWeather;
        ShowStats.IsChecked = config.ShowStats;
        ShowPets.IsChecked = !config.PetsHidden;
        HideTaskbar.IsChecked = config.HideTaskbar;
        ReserveSpace.IsChecked = config.ReserveSpace;
        Startup.IsChecked = StartupRegistry.IsEnabled();
        CityName.Text = config.City.Name;

        // Kéo thanh trượt sinh rất nhiều sự kiện: chỉ áp dụng khi đã dừng tay.
        _iconDebounce.Tick += (_, _) => { _iconDebounce.Stop(); Change(() => _config.IconSize = IconSize.Value); };
        IconSize.ValueChanged += (_, _) => { if (!_loading) { _iconDebounce.Stop(); _iconDebounce.Start(); } };
        Closed += (_, _) => { if (_iconDebounce.IsEnabled) { _iconDebounce.Stop(); Change(() => _config.IconSize = IconSize.Value); } };
        Bind(Animations, v => _config.Animations = v);
        Bind(ShowMedia, v => _config.ShowMedia = v);
        Bind(ShowClock, v => _config.ShowClock = v);
        Bind(ShowWeather, v => _config.ShowWeather = v);
        Bind(ShowStats, v => _config.ShowStats = v);
        Bind(ShowPets, v => _config.PetsHidden = !v);
        Bind(HideTaskbar, v => _config.HideTaskbar = v);
        Bind(ReserveSpace, v => _config.ReserveSpace = v);
        Startup.Click += (_, _) =>
        {
            try { StartupRegistry.Set(Startup.IsChecked == true); }
            catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException) { Log.Error("Đặt mở cùng Windows", e); }
        };
        CitySearch.Click += async (_, _) => await SearchCityAsync();
        CityResults.SelectionChanged += (_, _) =>
        {
            if (CityResults.SelectedItem is not ListBoxItem { Tag: City c }) return;
            CityName.Text = c.Name;
            Change(() => _config.City = c);
        };
        Quit.Click += (_, _) => quit();
        _loading = false;
    }

    private void Bind(CheckBox box, Action<bool> set) => box.Click += (_, _) => Change(() => set(box.IsChecked == true));

    private void Change(Action set)
    {
        if (_loading) return;
        set();
        _save();
        _applied();
    }

    private void BuildThemes()
    {
        foreach (var t in ThemeCatalog.All)
        {
            var swatch = new Border
            {
                Width = 150, Height = 40, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 12, 0),
                Background = new LinearGradientBrush(ThemeBrushes.ToColor(t.GroundTop), ThemeBrushes.ToColor(t.GroundBottom), 90),
            };
            var sprites = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var s in t.Props.Select(p => p.Sprite).Distinct().Take(4))
                sprites.Children.Add(new Image { Source = Sprites.Get(s), Width = 28, Height = 28, Margin = new Thickness(2, 6, 2, 6) });
            swatch.Child = sprites;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4) };
            row.Children.Add(swatch);
            row.Children.Add(new TextBlock { Text = t.Name, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            var item = new ListBoxItem { Content = row, Tag = t.Id };
            Themes.Items.Add(item);
            if (t.Id == ThemeCatalog.Find(_config.Theme).Id) Themes.SelectedItem = item;
        }
        Themes.SelectionChanged += (_, _) => { if (Themes.SelectedItem is ListBoxItem { Tag: string id }) Change(() => _config.Theme = id); };
    }

    private async Task SearchCityAsync()
    {
        CitySearch.IsEnabled = false;
        CityResults.Items.Clear();
        try
        {
            var found = await new WeatherClient(Http).SearchAsync(CityQuery.Text);
            foreach (var c in found) CityResults.Items.Add(new ListBoxItem { Content = c.Name, Tag = c });
            if (found.Count == 0) CityResults.Items.Add(new ListBoxItem { Content = "Không tìm thấy thành phố nào", IsEnabled = false });
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            CityResults.Items.Add(new ListBoxItem { Content = "Chưa kết nối được, thử lại sau", IsEnabled = false });
            Log.Error("Tìm thành phố", e);
        }
        finally { CitySearch.IsEnabled = true; }
    }
}
