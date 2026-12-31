using System.Globalization;
using System.Text.Json;

namespace CococreamDock.Core.Weather;

public sealed record City(string Name, double Lat, double Lon)
{
    public static City HaNoi { get; } = new("Hà Nội", 21.0285, 105.8542);
}

public sealed record WeatherNow(double Temperature, int Code, bool IsDay, double Min, double Max)
{
    public string Description => WeatherCodes.Text(Code);
    public string Sprite => WeatherCodes.Sprite(Code, IsDay);
}

/// <summary>Thời tiết từ Open-Meteo: miễn phí, không cần khoá, chỉ gửi toạ độ thành phố.</summary>
public sealed class WeatherClient(HttpClient http)
{
    public async Task<WeatherNow?> GetAsync(City city, CancellationToken ct = default)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"https://api.open-meteo.com/v1/forecast?latitude={city.Lat}&longitude={city.Lon}&current=temperature_2m,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=1");
        using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
        return ParseForecast(doc.RootElement);
    }

    public async Task<IReadOnlyList<City>> SearchAsync(string name, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name)) return [];
        var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(name.Trim())}&count=6&language=vi";
        using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
        return ParseCities(doc.RootElement);
    }

    /// <summary>Trả về null nếu thiếu trường hoặc sai kiểu, không ném lỗi.</summary>
    public static WeatherNow? ParseForecast(JsonElement root)
    {
        try { return ReadForecast(root); }
        catch (Exception e) when (e is InvalidOperationException or FormatException) { return null; }
    }

    public static IReadOnlyList<City> ParseCities(JsonElement root)
    {
        try { return ReadCities(root); }
        catch (Exception e) when (e is InvalidOperationException or FormatException) { return []; }
    }

    private static WeatherNow? ReadForecast(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("current", out var cur) || !cur.TryGetProperty("temperature_2m", out var temp)) return null;
        int code = cur.TryGetProperty("weather_code", out var c) ? c.GetInt32() : 0;
        bool day = !cur.TryGetProperty("is_day", out var d) || d.GetInt32() == 1;
        double min = temp.GetDouble(), max = min;
        if (root.TryGetProperty("daily", out var daily))
        {
            min = First(daily, "temperature_2m_min") ?? min;
            max = First(daily, "temperature_2m_max") ?? max;
        }
        return new WeatherNow(temp.GetDouble(), code, day, min, max);
    }

    private static IReadOnlyList<City> ReadCities(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array) return [];
        var list = new List<City>();
        foreach (var r in results.EnumerateArray())
        {
            if (!r.TryGetProperty("name", out var n) || !r.TryGetProperty("latitude", out var la) || !r.TryGetProperty("longitude", out var lo)) continue;
            var name = r.TryGetProperty("country", out var country) ? $"{n.GetString()}, {country.GetString()}" : n.GetString()!;
            list.Add(new City(name, la.GetDouble(), lo.GetDouble()));
        }
        return list;
    }

    private static double? First(JsonElement obj, string key) =>
        obj.TryGetProperty(key, out var arr) && arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0 && arr[0].ValueKind == JsonValueKind.Number
            ? arr[0].GetDouble() : null;
}

/// <summary>Mã thời tiết WMO mà Open-Meteo trả về.</summary>
public static class WeatherCodes
{
    public static string Text(int code) => code switch
    {
        0 => "Trời quang",
        1 or 2 => "Ít mây",
        3 => "Nhiều mây",
        45 or 48 => "Sương mù",
        >= 51 and <= 57 => "Mưa phùn",
        (>= 61 and <= 67) or (>= 80 and <= 82) => "Có mưa",
        (>= 71 and <= 77) or 85 or 86 => "Có tuyết",
        >= 95 and <= 99 => "Mưa dông",
        _ => "Có mây",
    };

    public static string Sprite(int code, bool isDay) => code switch
    {
        0 => isDay ? "sun" : "crescent-moon",
        1 or 2 => isDay ? "sun-behind-cloud" : "cloud",
        45 or 48 => "fog",
        (>= 51 and <= 67) or (>= 80 and <= 82) => "cloud-with-rain",
        (>= 71 and <= 77) or 85 or 86 => "snowflake",
        >= 95 and <= 99 => "cloud-with-lightning-and-rain",
        _ => "cloud",
    };
}
