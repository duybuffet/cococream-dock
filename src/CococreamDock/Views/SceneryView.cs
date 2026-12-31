using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using CococreamDock.Core.Scenery;
using CococreamDock.Services;

namespace CococreamDock.Views;

/// <summary>
/// Vẽ toàn bộ nền dock: quầng trời, phong cảnh, thân dock và hiệu ứng.
/// Icon và tiện ích nằm đè lên trên bằng XAML. Chuyển động giới hạn 25 khung hình/giây
/// (cửa sổ trong suốt được ghép bằng CPU nên vẽ lại càng thưa càng nhẹ máy).
/// </summary>
public sealed class SceneryView : FrameworkElement
{
    public const double Radius = 16, Sink = 3;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private TimeSpan _lastFrame;
    private SceneTheme _theme = ThemeCatalog.All[0];
    private ThemeBrushes _brushes = ThemeBrushes.For(ThemeCatalog.All[0]);
    private bool _animate;

    public SceneryView() => IsHitTestVisible = false;

    /// <summary>Chiều cao dải phong cảnh phía trên thân dock.</summary>
    public double BandHeight { get; set; } = 64;

    public SceneTheme Theme
    {
        get => _theme;
        set { _theme = value; _brushes = ThemeBrushes.For(value); InvalidateVisual(); }
    }

    public bool Animate
    {
        get => _animate;
        set
        {
            if (_animate == value) return;
            _animate = value;
            if (value) CompositionTarget.Rendering += OnFrame;
            else CompositionTarget.Rendering -= OnFrame;
            InvalidateVisual();
        }
    }

    private double T => _animate ? _clock.Elapsed.TotalSeconds : 0;

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed;
        if (now - _lastFrame < TimeSpan.FromMilliseconds(40) || !IsVisible) return;
        _lastFrame = now;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, horizon = BandHeight, t = T;
        if (w <= 0 || h <= horizon) return;
        var body = new Rect(0, horizon, w, h - horizon);

        dc.DrawRectangle(_brushes.Glow, null, new Rect(0, 0, w, horizon + Radius));
        if (Has(SceneEffect.Stars)) SceneryEffects.Stars(dc, w, horizon, t);
        if (Has(SceneEffect.Clouds)) SceneryEffects.Clouds(dc, w, horizon, t);

        dc.DrawRoundedRectangle(_brushes.Ground, _brushes.Edge, body, Radius, Radius);
        if (Has(SceneEffect.Shimmer))
        {
            dc.PushClip(new RectangleGeometry(body, Radius, Radius));
            SceneryEffects.Shimmer(dc, body, t);
            dc.Pop();
        }

        for (int i = 0; i < _theme.Props.Count; i++) DrawProp(dc, _theme.Props[i], i, w, horizon, t);
        for (int i = 0; i < _theme.Movers.Count; i++) DrawMover(dc, _theme.Movers[i], i, w, horizon, t);

        if (Has(SceneEffect.Fireflies)) SceneryEffects.Fireflies(dc, w, horizon, t);
        if (Has(SceneEffect.Petals)) SceneryEffects.Petals(dc, w, h, t);
    }

    private bool Has(SceneEffect e) => _theme.Effects.Contains(e);

    private void DrawProp(DrawingContext dc, Prop p, int i, double w, double horizon, double t)
    {
        double cx = p.X * w, top = horizon - p.Lift - p.Size + Sink, dx = 0, dy = 0, opacity = 1, angle = 0;
        switch (p.Motion)
        {
            case PropMotion.Bob: dy = Math.Sin(t * 2 + i) * 1.5; break;
            case PropMotion.Float: dy = Math.Sin(t * 0.8 + i) * 3; dx = Math.Cos(t * 0.5 + i) * 3; break;
            case PropMotion.Sway: angle = Math.Sin(t * 1.6 + i) * 7; break;
            case PropMotion.Twinkle: opacity = 0.8 + 0.2 * Math.Sin(t * 2.5 + i); break;
        }
        if (p.Sprite == "red-paper-lantern") SceneryEffects.Glow(dc, new Point(cx + dx, top + p.Size * 0.55 + dy), p.Size * 1.3, 0.35 + 0.1 * Math.Sin(t * 3 + i));
        var rect = new Rect(cx - p.Size / 2 + dx, top + dy, p.Size, p.Size);
        DrawSprite(dc, p.Sprite, rect, p.Flip, opacity, angle, new Point(cx + dx, top + dy));
    }

    private void DrawMover(DrawingContext dc, Mover m, int i, double w, double horizon, double t)
    {
        double span = w + m.Size * 2, travel = (m.Phase * span + t * Math.Abs(m.Speed)) % span;
        double x = (m.Speed >= 0 ? travel : span - travel) - m.Size;
        double y = horizon - m.Lift - m.Size + Sink + (m.Bob ? Math.Sin(t * 2.2 + i) * 2 : Math.Abs(Math.Sin(t * 6 + i)) * -1.2);
        bool flip = (m.Speed > 0) != m.FacesRight;
        DrawSprite(dc, m.Sprite, new Rect(x, y, m.Size, m.Size), flip, 1, 0, default);
    }

    private static void DrawSprite(DrawingContext dc, string name, Rect r, bool flip, double opacity, double angle, Point pivot)
    {
        if (Sprites.Get(name) is not { } img) return;
        int pushed = 0;
        if (angle != 0) { dc.PushTransform(new RotateTransform(angle, pivot.X, pivot.Y)); pushed++; }
        if (flip) { dc.PushTransform(new ScaleTransform(-1, 1, r.X + r.Width / 2, 0)); pushed++; }
        if (opacity < 1) { dc.PushOpacity(opacity); pushed++; }
        dc.DrawImage(img, r);
        for (; pushed > 0; pushed--) dc.Pop();
    }
}

/// <summary>Bút vẽ dựng sẵn cho một theme (đóng băng để vẽ nhanh).</summary>
internal sealed record ThemeBrushes(Brush Glow, Brush Ground, Pen Edge)
{
    public static Color ToColor(uint argb) => Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    public static Brush Solid(uint argb) { var b = new SolidColorBrush(ToColor(argb)); b.Freeze(); return b; }

    public static ThemeBrushes For(SceneTheme t)
    {
        var sky = ToColor(t.SkyGlow);
        var glow = new RadialGradientBrush(sky, Color.FromArgb(0, sky.R, sky.G, sky.B))
        { Center = new Point(0.5, 1), GradientOrigin = new Point(0.5, 1), RadiusX = 0.55, RadiusY = 1.1 };
        var ground = new LinearGradientBrush(ToColor(t.GroundTop), ToColor(t.GroundBottom), 90);
        var edge = new Pen(new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)), 1);
        glow.Freeze(); ground.Freeze(); edge.Freeze();
        return new ThemeBrushes(glow, ground, edge);
    }
}
