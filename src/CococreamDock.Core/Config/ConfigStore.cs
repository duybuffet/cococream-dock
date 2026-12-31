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
            return Normalize(JsonSerializer.Deserialize<DockConfig>(File.ReadAllText(FilePath), Options) ?? new DockConfig());
        }
        catch (Exception e) when (e is JsonException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            try { File.Copy(FilePath, Path.Combine(directory, "config-broken.json"), overwrite: true); } catch (Exception copy) when (copy is IOException or UnauthorizedAccessException) { }
            return new DockConfig();
        }
    }

    /// <summary>Tệp sửa tay có thể ghi "Pinned": null, bỏ bớt thú lỗi hoặc thiếu thành phố.</summary>
    private static DockConfig Normalize(DockConfig c)
    {
        c.Pinned = (c.Pinned ?? []).Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        c.Pets = (c.Pets ?? []).Where(p => p != null).Take(Pets.PetCare.MaxPets).ToList();
        c.City ??= Weather.City.HaNoi;
        c.IconSize = Math.Clamp(c.IconSize, 32, 64);
        return c;
    }

    public void Save(DockConfig config)
    {
        Directory.CreateDirectory(directory);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(config, Options));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
