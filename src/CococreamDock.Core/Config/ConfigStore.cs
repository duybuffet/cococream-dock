using System.Text.Json;
using System.Text.Json.Serialization;

namespace CococreamDock.Core.Config;

/// <summary>Đọc ghi config.json. Tệp hỏng thì giữ lại bản sao rồi dùng cấu hình mặc định.</summary>
public sealed class ConfigStore(string directory)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public string FilePath { get; } = Path.Combine(directory, "config.json");

    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CococreamDock");

    public DockConfig Load()
    {
        if (!File.Exists(FilePath)) return new DockConfig();
        try
        {
            return JsonSerializer.Deserialize<DockConfig>(File.ReadAllText(FilePath), Options) ?? new DockConfig();
        }
        catch (Exception e) when (e is JsonException or IOException or NotSupportedException)
        {
            try { File.Copy(FilePath, Path.Combine(directory, "config-broken.json"), overwrite: true); } catch (IOException) { }
            return new DockConfig();
        }
    }

    public void Save(DockConfig config)
    {
        Directory.CreateDirectory(directory);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(config, Options));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
