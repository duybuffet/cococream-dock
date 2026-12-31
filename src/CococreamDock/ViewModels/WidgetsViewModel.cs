using System.Globalization;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Threading;
using CococreamDock.Core.Config;
using CococreamDock.Core.Lunar;
using CococreamDock.Core.Weather;
using CococreamDock.Services;

namespace CococreamDock.ViewModels;

public sealed class WidgetsViewModel : ObservableObject
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly string[] Weekdays = ["CN", "T2", "T3", "T4", "T5", "T6", "T7"];

    private readonly DockConfig _config;
    private readonly WeatherClient _weather = new(Http);
    private readonly SystemStats _stats = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private DateTime _weatherAt = DateTime.MinValue;
    private City? _weatherCity;

    private string _time = "", _date = "", _lunar = "", _temp = "", _weatherText = "";
    private ImageSource? _weatherIcon;
    private int _cpu, _ram;

    public WidgetsViewModel(DockConfig config)
    {
        _config = config;
        _timer.Tick += (_, _) => Tick();
    }

    public MediaViewModel Media { get; } = new();
    public string Time { get => _time; private set => Set(ref _time, value); }
    public string Date { get => _date; private set => Set(ref _date, value); }
    public string Lunar { get => _lunar; private set => Set(ref _lunar, value); }
    public string Temperature { get => _temp; private set => Set(ref _temp, value); }
    public string WeatherText { get => _weatherText; private set => Set(ref _weatherText, value); }
    public ImageSource? WeatherIcon { get => _weatherIcon; private set => Set(ref _weatherIcon, value); }
    public int Cpu { get => _cpu; private set => Set(ref _cpu, value); }
    public int Ram { get => _ram; private set => Set(ref _ram, value); }

    public bool ShowClock => _config.ShowClock;
    public bool ShowWeather => _config.ShowWeather;
    public bool ShowMedia => _config.ShowMedia && Media.HasMedia;
    public bool ShowStats => _config.ShowStats;

    public void Start()
    {
        Media.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MediaViewModel.HasMedia)) Raise(nameof(ShowMedia)); };
        _ = Media.StartAsync();
        Tick();
        _timer.Start();
    }

    /// <summary>Gọi lại sau khi đổi cấu hình (bật tắt tiện ích, đổi thành phố).</summary>
    public void ConfigChanged()
    {
        foreach (var n in new[] { nameof(ShowClock), nameof(ShowWeather), nameof(ShowMedia), nameof(ShowStats) }) Raise(n);
        if (_weatherCity != _config.City) _weatherAt = DateTime.MinValue;
        Tick();
    }

    private void Tick()
    {
        var now = DateTime.Now;
        Time = now.ToString("HH:mm", CultureInfo.InvariantCulture);
        Date = $"{Weekdays[(int)now.DayOfWeek]}, {now:dd/MM}";
        var l = VietnameseLunar.FromSolar(DateOnly.FromDateTime(now));
        Lunar = $"Âm {l.Day}/{l.Month}{(l.IsLeapMonth ? " nhuận" : "")}";
        if (_config.ShowStats) (Cpu, Ram) = _stats.Read();
        if (_config.ShowWeather && now - _weatherAt > TimeSpan.FromMinutes(20)) _ = RefreshWeatherAsync();
    }

    private async Task RefreshWeatherAsync()
    {
        _weatherAt = DateTime.Now;
        var city = _weatherCity = _config.City;
        try
        {
            var w = await _weather.GetAsync(city);
            if (w == null || city != _config.City) return;
            Temperature = $"{Math.Round(w.Temperature)}°";
            WeatherText = w.Description;
            WeatherIcon = Sprites.Get(w.Sprite);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _weatherAt = DateTime.Now - TimeSpan.FromMinutes(18);   // thử lại sau ~2 phút
            Log.Error("Lấy thời tiết", e);
        }
    }
}
