using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CococreamDock.Core.Config;
using CococreamDock.Core.Pets;
using CococreamDock.Services;

namespace CococreamDock.Views;

/// <summary>Lớp thú nuôi đi lại trên mép dock. Bấm vào thú để chăm.</summary>
public sealed class PetLayer : Canvas
{
    private const double Size = 40, Speed = 16;
    private readonly DockConfig _config;
    private readonly Action _save;
    private readonly List<PetSprite> _pets = [];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly Random _rng = new();
    private DateTime _lastCare = DateTime.MinValue, _lastSave = DateTime.Now;

    public PetLayer(DockConfig config, Action save)
    {
        _config = config;
        _save = save;
        ClipToBounds = false;
        _timer.Tick += (_, _) => Step(0.04);
        // Lần dựng đầu chạy trước khi dock có bề rộng: rải thú ra khi biết bề rộng thật.
        SizeChanged += (_, e) =>
        {
            if (e.PreviousSize.Width >= 1) return;
            foreach (var s in _pets) s.X = _rng.NextDouble() * Math.Max(1, e.NewSize.Width - Size);
            Step(0);
        };
    }

    public double Horizon { get; set; } = 64;

    public bool Animate { get => _timer.IsEnabled; set { if (value) _timer.Start(); else _timer.Stop(); } }

    /// <summary>Dựng lại theo danh sách thú trong cấu hình.</summary>
    public void Sync()
    {
        // Giữ chỗ đứng cũ để đổi cài đặt không làm thú nhảy lung tung.
        var old = _pets.ToDictionary(s => s.State.Id, s => (s.X, s.Dir));
        Children.Clear();
        _pets.Clear();
        if (_config.PetsHidden) return;
        foreach (var p in _config.Pets)
        {
            var (x, dir) = old.TryGetValue(p.Id, out var o) ? o : (_rng.NextDouble() * Math.Max(1, ActualWidth - Size), _rng.Next(2) == 0 ? -1 : 1);
            var s = new PetSprite(p, PetKinds.Find(p.Kind), Size) { X = x, Dir = dir };
            s.Root.MouseLeftButtonUp += (_, e) => { e.Handled = true; OpenCare(s); };
            Children.Add(s.Root);
            _pets.Add(s);
        }
        Step(0);
    }

    private void Step(double dt)
    {
        var now = DateTime.Now;
        if (now - _lastCare > TimeSpan.FromMinutes(1))
        {
            _lastCare = now;
            foreach (var p in _config.Pets) PetCare.Tick(p, DateTimeOffset.Now);
        }
        if (now - _lastSave > TimeSpan.FromMinutes(5)) { _lastSave = now; _save(); }

        double max = Math.Max(0, ActualWidth - Size);
        foreach (var s in _pets)
        {
            s.Pause -= dt;
            if (!s.State.Asleep && s.Pause <= 0)
            {
                s.X += s.Dir * Speed * dt;
                if (s.X <= 0 || s.X >= max) { s.X = Math.Clamp(s.X, 0, max); s.Dir = -s.Dir; }
                // Thỉnh thoảng dừng lại nhìn quanh hoặc quay đầu.
                if (_rng.NextDouble() < dt / 6) s.Pause = 1.5 + _rng.NextDouble() * 3;
                if (_rng.NextDouble() < dt / 10) s.Dir = -s.Dir;
            }
            bool walking = !s.State.Asleep && s.Pause <= 0;
            double hop = walking ? Math.Abs(Math.Sin(now.TimeOfDay.TotalSeconds * 8 + s.X)) * 2 : 0;
            s.Render(Horizon - Size + SceneryView.Sink - hop, now);
        }
    }

    private void OpenCare(PetSprite s)
    {
        Window.GetWindow(this)?.Activate();
        var popup = new PetCarePopup(s.State, s.Kind, action =>
        {
            switch (action)
            {
                case PetAction.Feed: PetCare.Feed(s.State); s.Flash("meat-on-bone"); break;
                case PetAction.Play: PetCare.Play(s.State); s.Flash(_rng.Next(2) == 0 ? "yarn" : "tennis"); break;
                case PetAction.Stroke: PetCare.Stroke(s.State); s.Flash("red-heart"); break;
                case PetAction.Sleep: PetCare.ToggleSleep(s.State); break;
            }
            _save();
        }) { PlacementTarget = s.Root, Placement = System.Windows.Controls.Primitives.PlacementMode.Top };
        popup.IsOpen = true;
    }
}

/// <summary>Hình một con thú cùng biểu tượng nhỏ phía trên (zzz, tim, đồ ăn).</summary>
internal sealed class PetSprite
{
    private readonly Image _body = new() { Stretch = Stretch.Uniform }, _badge = new() { Width = 18, Height = 18 };
    private readonly ScaleTransform _flip = new(1, 1);
    private DateTime _flashUntil;
    private string? _flash;

    public PetSprite(PetState state, PetKind kind, double size)
    {
        State = state;
        Kind = kind;
        _body.Source = Sprites.Get(kind.Sprite);
        _body.Width = _body.Height = size;
        _body.RenderTransformOrigin = new Point(0.5, 0.5);
        _body.RenderTransform = _flip;
        Root = new Canvas { Width = size, Height = size, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = state.Name };
        Root.Children.Add(_body);
        Root.Children.Add(_badge);
        Canvas.SetLeft(_badge, size * 0.6);
        Canvas.SetTop(_badge, -14);
    }

    public PetState State { get; }
    public PetKind Kind { get; }
    public Canvas Root { get; }
    public double X { get; set; }
    public int Dir { get; set; } = 1;
    public double Pause { get; set; }

    public void Flash(string sprite) { _flash = sprite; _flashUntil = DateTime.Now.AddSeconds(2.5); }

    public void Render(double top, DateTime now)
    {
        Canvas.SetLeft(Root, X);
        Canvas.SetTop(Root, top);
        _flip.ScaleX = (Dir > 0) != Kind.FacesRight ? -1 : 1;
        var badge = now < _flashUntil ? _flash : State.Asleep ? "zzz" : null;
        _badge.Source = badge == null ? null : Sprites.Get(badge);
        _badge.Opacity = badge == "zzz" ? 0.6 + 0.4 * Math.Sin(now.TimeOfDay.TotalSeconds * 2) : 1;
    }
}
