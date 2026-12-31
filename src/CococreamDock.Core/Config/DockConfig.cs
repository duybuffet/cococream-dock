using CococreamDock.Core.Pets;
using CococreamDock.Core.Weather;

namespace CococreamDock.Core.Config;

public sealed class DockConfig
{
    public string Theme { get; set; } = "dong-que";
    /// <summary>Đường dẫn .exe hoặc .lnk, theo thứ tự trên dock.</summary>
    public List<string> Pinned { get; set; } = [];
    public double IconSize { get; set; } = 44;
    public bool Animations { get; set; } = true;

    public bool ShowClock { get; set; } = true;
    public bool ShowWeather { get; set; } = true;
    public bool ShowMedia { get; set; } = true;
    public bool ShowStats { get; set; } = false;
    public City City { get; set; } = City.HaNoi;

    public List<PetState> Pets { get; set; } = [];
    public bool PetsHidden { get; set; }

    public bool HideTaskbar { get; set; } = true;
    /// <summary>Chừa chỗ cho dock để cửa sổ phóng to không nằm đè lên.</summary>
    public bool ReserveSpace { get; set; } = true;

    /// <summary>Trạng thái taskbar trước khi app ẩn nó, để trả lại đúng như cũ kể cả sau khi app văng.</summary>
    public bool TaskbarHiddenByUs { get; set; }
    public bool TaskbarWasAutoHide { get; set; }
    public bool FirstRunDone { get; set; }
}
