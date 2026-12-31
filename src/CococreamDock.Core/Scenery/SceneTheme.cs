namespace CococreamDock.Core.Scenery;

public enum PropMotion { None, Bob, Sway, Twinkle, Float }

public enum SceneEffect { Clouds, Stars, Shimmer, Petals, Fireflies }

/// <summary>Một hình đứng yên trên dải phong cảnh.</summary>
/// <param name="X">Vị trí ngang, 0..1 theo bề rộng dock.</param>
/// <param name="Size">Cạnh hình, px.</param>
/// <param name="Lift">Đáy hình cao hơn mép trên thân dock bao nhiêu px; âm là chìm xuống (thuyền trên nước).</param>
public sealed record Prop(string Sprite, double X, double Size, double Lift = 0, PropMotion Motion = PropMotion.None, bool Flip = false);

/// <summary>Một hình chạy ngang qua dock rồi quay vòng.</summary>
/// <param name="Speed">px/giây; âm là đi sang trái.</param>
/// <param name="FacesRight">Hình gốc quay mặt sang phải.</param>
/// <param name="Phase">Lệch vị trí ban đầu, 0..1.</param>
public sealed record Mover(string Sprite, double Size, double Speed, double Lift = 0, bool FacesRight = false, double Phase = 0, bool Bob = false);

/// <param name="GroundTop">Màu thân dock phía trên, dạng 0xAARRGGBB.</param>
/// <param name="SkyGlow">Quầng màu nhạt phía sau phong cảnh, mờ dần lên trên.</param>
/// <param name="Panel">Nền ô tiện ích.</param>
/// <param name="Ink">Màu chữ.</param>
public sealed record SceneTheme(
    string Id,
    string Name,
    uint GroundTop,
    uint GroundBottom,
    uint SkyGlow,
    uint Panel,
    uint Ink,
    IReadOnlyList<Prop> Props,
    IReadOnlyList<Mover> Movers,
    IReadOnlyList<SceneEffect> Effects)
{
    public IEnumerable<string> Sprites => Props.Select(p => p.Sprite).Concat(Movers.Select(m => m.Sprite)).Distinct();
}
