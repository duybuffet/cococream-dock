using System.Windows;
using System.Windows.Media;
using CococreamDock.Services;

namespace CococreamDock.Views;

/// <summary>Hiệu ứng vẽ bằng code. Vị trí sinh từ hàm băm theo chỉ số nên không cần lưu trạng thái.</summary>
internal static class SceneryEffects
{
    private static readonly Brush StarBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 250, 225)));
    private static readonly Brush ShimmerBrush = Freeze(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)));
    private static readonly Brush PetalBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 183, 197)));
    private static readonly Brush FireflyBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 236, 140)));
    private static readonly Brush GlowBrush = Freeze(new RadialGradientBrush(Color.FromRgb(255, 190, 90), Color.FromArgb(0, 255, 190, 90)));

    /// <summary>Số giả ngẫu nhiên 0..1 ổn định theo (i, salt).</summary>
    public static double Hash(int i, int salt)
    {
        ulong z = (ulong)(i * 7919 + salt * 104729) + 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return (z ^ (z >> 31)) % 10000 / 10000.0;
    }

    public static void Stars(DrawingContext dc, double w, double horizon, double t)
    {
        int n = (int)(w / 18);
        for (int i = 0; i < n; i++)
        {
            double x = Hash(i, 1) * w, y = Hash(i, 2) * (horizon - 8) + 2, r = 0.6 + Hash(i, 3) * 1.1;
            dc.PushOpacity(0.35 + 0.65 * (0.5 + 0.5 * Math.Sin(t * (1 + Hash(i, 4) * 2) + i)));
            dc.DrawEllipse(StarBrush, null, new Point(x, y), r, r);
            dc.Pop();
        }
    }

    public static void Clouds(DrawingContext dc, double w, double horizon, double t)
    {
        if (Sprites.Get("cloud") is not { } cloud) return;
        for (int i = 0; i < 3; i++)
        {
            double size = 30 + Hash(i, 5) * 16, span = w + size * 2;
            double x = (Hash(i, 6) * span + t * (4 + Hash(i, 7) * 4)) % span - size;
            double y = 4 + Hash(i, 8) * (horizon * 0.35);
            dc.PushOpacity(0.85);
            dc.DrawImage(cloud, new Rect(x, y, size, size * 0.8));
            dc.Pop();
        }
    }

    public static void Shimmer(DrawingContext dc, Rect body, double t)
    {
        int n = (int)(body.Width / 26);
        for (int i = 0; i < n; i++)
        {
            double len = 8 + Hash(i, 9) * 18, x = (Hash(i, 10) * body.Width + t * (3 + Hash(i, 11) * 5)) % (body.Width + len) - len;
            double y = body.Top + 4 + Hash(i, 12) * (body.Height - 8);
            dc.PushOpacity(0.3 + 0.7 * (0.5 + 0.5 * Math.Sin(t * 1.5 + i)));
            dc.DrawRoundedRectangle(ShimmerBrush, null, new Rect(body.Left + x, y, len, 1.4), 0.7, 0.7);
            dc.Pop();
        }
    }

    public static void Petals(DrawingContext dc, double w, double h, double t)
    {
        for (int i = 0; i < 22; i++)
        {
            double speed = 10 + Hash(i, 13) * 12, y = (Hash(i, 14) * h + t * speed) % (h + 10) - 5;
            double x = Hash(i, 15) * w + Math.Sin(t * 0.9 + i) * 10;
            dc.PushTransform(new RotateTransform(t * 40 + i * 37, x, y));
            dc.DrawEllipse(PetalBrush, null, new Point(x, y), 3.2, 1.8);
            dc.Pop();
        }
    }

    public static void Fireflies(DrawingContext dc, double w, double horizon, double t)
    {
        for (int i = 0; i < 12; i++)
        {
            double x = Hash(i, 16) * w + Math.Sin(t * 0.4 + i) * 14, y = horizon * (0.3 + Hash(i, 17) * 0.6) + Math.Cos(t * 0.6 + i * 2) * 6;
            double a = 0.5 + 0.5 * Math.Sin(t * 2 + i * 1.7);
            Glow(dc, new Point(x, y), 7, 0.5 * a);
            dc.PushOpacity(a);
            dc.DrawEllipse(FireflyBrush, null, new Point(x, y), 1.4, 1.4);
            dc.Pop();
        }
    }

    public static void Glow(DrawingContext dc, Point c, double r, double alpha)
    {
        dc.PushOpacity(Math.Clamp(alpha, 0, 1));
        dc.DrawEllipse(GlowBrush, null, c, r, r);
        dc.Pop();
    }

    private static Brush Freeze(Brush b) { b.Freeze(); return b; }
}
