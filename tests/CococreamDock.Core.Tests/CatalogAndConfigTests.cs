using System.Text.Json;
using CococreamDock.Core.Config;
using CococreamDock.Core.Pets;
using CococreamDock.Core.Scenery;
using CococreamDock.Core.Weather;

namespace CococreamDock.Core.Tests;

public class CatalogAndConfigTests
{
    private static string AssetsDir()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            var p = Path.Combine(d.FullName, "assets", "fluent");
            if (Directory.Exists(p)) return p;
        }
        throw new DirectoryNotFoundException("assets/fluent");
    }

    [Fact]
    public void EverySpriteUsedHasAnAssetFile()
    {
        var dir = AssetsDir();
        var used = ThemeCatalog.All.SelectMany(t => t.Sprites)
            .Concat(PetKinds.All.Select(k => k.Sprite))
            .Concat(new[] { 0, 2, 3, 45, 61, 71, 95 }.SelectMany(c => new[] { WeatherCodes.Sprite(c, true), WeatherCodes.Sprite(c, false) }));
        var missing = used.Distinct().Where(s => !File.Exists(Path.Combine(dir, s + ".png"))).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void ThemesHaveUniqueIdsAndPropsInsideDock()
    {
        Assert.Equal(ThemeCatalog.All.Count, ThemeCatalog.All.Select(t => t.Id).Distinct().Count());
        Assert.All(ThemeCatalog.All.SelectMany(t => t.Props), p => Assert.InRange(p.X, 0, 1));
        Assert.Equal("dong-que", ThemeCatalog.Find("khong-co").Id);
    }

    [Fact]
    public void ParsesForecast()
    {
        using var doc = JsonDocument.Parse("""
            {"current":{"temperature_2m":24.3,"weather_code":2,"is_day":0},
             "daily":{"temperature_2m_max":[29.1],"temperature_2m_min":[21.0]}}
            """);
        var w = WeatherClient.ParseForecast(doc.RootElement)!;
        Assert.Equal((24.3, 21.0, 29.1, false), (w.Temperature, w.Min, w.Max, w.IsDay));
        Assert.Equal("Ít mây", w.Description);
        Assert.Equal("cloud", w.Sprite);
    }

    [Fact]
    public void ParsesCitiesAndToleratesMissingFields()
    {
        using var doc = JsonDocument.Parse("""
            {"results":[{"name":"Đà Lạt","latitude":11.94,"longitude":108.45,"country":"Việt Nam"},{"name":"X"}]}
            """);
        var c = Assert.Single(WeatherClient.ParseCities(doc.RootElement));
        Assert.Equal("Đà Lạt, Việt Nam", c.Name);
        Assert.Null(WeatherClient.ParseForecast(JsonDocument.Parse("{}").RootElement));
    }

    [Fact]
    public void ParsersReturnNothingOnWrongTypesInsteadOfThrowing()
    {
        Assert.Null(WeatherClient.ParseForecast(JsonDocument.Parse("""{"current":{"temperature_2m":"nóng"}}""").RootElement));
        Assert.Empty(WeatherClient.ParseCities(JsonDocument.Parse("""{"results":[{"name":1,"latitude":"x","longitude":2}]}""").RootElement));
        Assert.Empty(WeatherClient.ParseCities(JsonDocument.Parse("[]").RootElement));
    }

    [Fact]
    public void HandEditedConfigWithNullsIsNormalized()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cococream-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new ConfigStore(dir);
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.FilePath, """{"Pinned":null,"Pets":null,"City":null,"IconSize":500,"TaskbarHiddenByUs":true}""");
            var c = store.Load();
            Assert.Empty(c.Pinned);
            Assert.Empty(c.Pets);
            Assert.Equal("Hà Nội", c.City.Name);
            Assert.Equal(64, c.IconSize);
            Assert.True(c.TaskbarHiddenByUs);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void ConfigRoundTripsAndRecoversFromBrokenFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cococream-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new ConfigStore(dir);
            var c = new DockConfig { Theme = "tet", City = new City("Huế", 16.46, 107.59) };
            c.Pinned.Add(@"C:\Windows\explorer.exe");
            c.Pets.Add(PetCare.Adopt(PetKinds.Find("rabbit"), "Bông"));
            store.Save(c);

            var back = store.Load();
            Assert.Equal("tet", back.Theme);
            Assert.Equal("Huế", back.City.Name);
            Assert.Equal("Bông", Assert.Single(back.Pets).Name);
            Assert.Single(back.Pinned);

            File.WriteAllText(store.FilePath, "{ hỏng");
            Assert.Equal("dong-que", store.Load().Theme);
            Assert.True(File.Exists(Path.Combine(dir, "config-broken.json")));
        }
        finally { Directory.Delete(dir, true); }
    }
}
