using static CococreamDock.Core.Scenery.PropMotion;
using static CococreamDock.Core.Scenery.SceneEffect;

namespace CococreamDock.Core.Scenery;

/// <summary>Các bộ phong cảnh, ghép từ Fluent Emoji. Thứ tự trong danh sách Props là thứ tự vẽ (sau đè trước).</summary>
public static partial class ThemeCatalog
{
    public static IReadOnlyList<SceneTheme> All { get; } = [DongQue(), PhoDen(), Bien(), ThaoNguyen(), KhungLong(), KhongGian(), Tet()];

    public static SceneTheme Find(string? id) => All.FirstOrDefault(t => t.Id == id) ?? All[0];

    private static Prop P(string s, double x, double size, double lift = 0, PropMotion m = None, bool flip = false) => new(s, x, size, lift, m, flip);

    private static SceneTheme DongQue() => new("dong-que", "Đồng quê",
        0xFF7DB85A, 0xFF46813A, 0x66BFE6FF, 0x55203A18, 0xFFFFFFFF,
        [
            P("kite", 0.50, 28, 34, Float),
            P("hut", 0.05, 46), P("palm-tree", 0.11, 56), P("sheaf-of-rice", 0.17, 30), P("sheaf-of-rice", 0.205, 24),
            P("farmer", 0.26, 36), P("water-buffalo", 0.33, 42), P("seedling", 0.40, 20), P("house", 0.55, 40),
            P("palm-tree", 0.62, 50), P("houses", 0.72, 46), P("sheaf-of-rice", 0.80, 28), P("palm-tree", 0.88, 54), P("hut", 0.95, 42),
        ],
        [new("duck", 24, -12), new("motor-scooter", 28, -40, Phase: 0.5), new("bird", 16, -25, Lift: 42, Phase: 0.2)],
        [Clouds]);

    private static SceneTheme PhoDen() => new("pho-den", "Phố lồng đèn",
        0xFF2C3E7A, 0xFF121838, 0x80302060, 0x66000000, 0xFFFFFFFF,
        [
            P("crescent-moon", 0.52, 26, 40),
            P("houses", 0.06, 46), P("house", 0.16, 42), P("houses", 0.30, 46), P("house", 0.44, 42),
            P("houses", 0.62, 46), P("house", 0.74, 42), P("houses", 0.86, 46), P("house", 0.96, 40),
            P("red-paper-lantern", 0.11, 18, 34, Sway), P("red-paper-lantern", 0.23, 18, 34, Sway), P("red-paper-lantern", 0.37, 18, 34, Sway),
            P("red-paper-lantern", 0.57, 18, 34, Sway), P("red-paper-lantern", 0.68, 18, 34, Sway), P("red-paper-lantern", 0.80, 18, 34, Sway),
            P("canoe", 0.40, 34, -12, Bob), P("lotus", 0.90, 18, -14, Bob),
        ],
        [new("canoe", 30, 10, Lift: -12, Bob: true), new("bicycle", 24, -30, Phase: 0.3), new("motor-scooter", 26, 45, Phase: 0.7)],
        [Stars, Shimmer, Fireflies]);

    private static SceneTheme Bien() => new("bien", "Biển xanh",
        0xFF3BA7D9, 0xFF1A559C, 0x66FFE7B0, 0x55002040, 0xFFFFFFFF,
        [
            P("sun", 0.45, 34, 38, Twinkle),
            P("desert-island", 0.06, 50), P("palm-tree", 0.14, 56), P("beach-with-umbrella", 0.22, 34), P("crab", 0.28, 18),
            P("palm-tree", 0.78, 52), P("beach-with-umbrella", 0.86, 32), P("desert-island", 0.94, 46),
        ],
        [
            new("sailboat", 40, 12, Lift: -8, Bob: true), new("dolphin", 28, -35, Lift: -10, Phase: 0.4, Bob: true),
            new("spouting-whale", 38, 6, Lift: -14, Phase: 0.6, Bob: true), new("bird", 16, 30, Lift: 44, Phase: 0.1),
        ],
        [Clouds, Shimmer]);
}
