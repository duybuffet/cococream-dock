using static CococreamDock.Core.Scenery.PropMotion;
using static CococreamDock.Core.Scenery.SceneEffect;

namespace CococreamDock.Core.Scenery;

public static partial class ThemeCatalog
{
    private static SceneTheme ThaoNguyen() => new("thao-nguyen", "Thảo nguyên",
        0xFFE0A85A, 0xFF9E6129, 0x80FFB060, 0x55402008, 0xFFFFFFFF,
        [
            P("sun", 0.50, 46, 18),
            P("deciduous-tree", 0.06, 50), P("giraffe", 0.12, 56), P("deciduous-tree", 0.24, 44), P("elephant", 0.32, 46),
            P("rhinoceros", 0.44, 34), P("flamingo", 0.52, 28, -4), P("deciduous-tree", 0.58, 52), P("zebra", 0.66, 36),
            P("giraffe", 0.74, 50, 0, None, true), P("elephant", 0.84, 48, 0, None, true), P("deciduous-tree", 0.93, 46),
        ],
        [new("zebra", 32, -18, Phase: 0.3), new("bird", 16, -30, Lift: 44), new("bird", 13, -27, Lift: 50, Phase: 0.35)],
        []);

    private static SceneTheme KhungLong() => new("khung-long", "Khủng long",
        0xFF6FA34A, 0xFF5A3A22, 0x66C8F0B0, 0x55203010, 0xFFFFFFFF,
        [
            P("palm-tree", 0.05, 54), P("herb", 0.10, 24), P("sauropod", 0.17, 56), P("palm-tree", 0.27, 50),
            P("mountain", 0.36, 44), P("volcano", 0.48, 60), P("mountain", 0.58, 38), P("herb", 0.64, 22),
            P("t-rex", 0.70, 42), P("palm-tree", 0.80, 52), P("sauropod", 0.88, 44, 0, None, true), P("palm-tree", 0.95, 50),
        ],
        [new("t-rex", 38, -22, Phase: 0.5), new("bird", 18, 35, Lift: 46)],
        [Clouds]);

    private static SceneTheme KhongGian() => new("khong-gian", "Không gian",
        0xFF8E8AA8, 0xFF26233A, 0x90140A40, 0x66000000, 0xFFFFFFFF,
        [
            P("globe-showing-asia-australia", 0.10, 40, 30, Float), P("satellite", 0.45, 28, 40, Float),
            P("ringed-planet", 0.62, 36, 32, Float), P("full-moon", 0.93, 24, 42, Twinkle),
            P("rocket", 0.20, 44), P("astronaut", 0.30, 34, 0, Bob), P("astronaut", 0.72, 30, 0, Bob, true),
            P("flying-saucer", 0.84, 32, 28, Float),
        ],
        [new("flying-saucer", 28, 25, Lift: 46, Bob: true), new("comet", 22, -60, Lift: 52, Phase: 0.3)],
        [Stars]);

    private static SceneTheme Tet() => new("tet", "Tết",
        0xFFD9342B, 0xFF861610, 0x66FFD0C0, 0x55400000, 0xFFFFF4D6,
        [
            P("cherry-blossom", 0.03, 20, 34), P("cherry-blossom", 0.07, 16, 44), P("cherry-blossom", 0.10, 18, 28),
            P("cherry-blossom", 0.90, 18, 30), P("cherry-blossom", 0.94, 16, 42), P("cherry-blossom", 0.97, 20, 26),
            P("fireworks", 0.62, 30, 36, Twinkle), P("kite", 0.45, 24, 40, Float),
            P("houses", 0.35, 46), P("dragon", 0.52, 50, 4, Bob), P("houses", 0.72, 44),
            P("red-paper-lantern", 0.18, 20, 30, Sway), P("firecracker", 0.25, 24, 24, Sway),
            P("red-paper-lantern", 0.80, 20, 30, Sway), P("firecracker", 0.86, 24, 24, Sway),
        ],
        [new("motor-scooter", 28, -40, Phase: 0.2)],
        [Petals]);
}
