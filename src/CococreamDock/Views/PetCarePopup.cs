using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using CococreamDock.Core.Pets;
using CococreamDock.Services;

namespace CococreamDock.Views;

public enum PetAction { Feed, Play, Stroke, Sleep }

/// <summary>Bảng chăm thú: tên, tâm trạng, ba thanh chỉ số và bốn nút.</summary>
internal sealed class PetCarePopup : Popup
{
    private static readonly Brush Panel = ThemeBrushes.Solid(0xF0202228), Dim = ThemeBrushes.Solid(0xFFB8BCC6), Track = ThemeBrushes.Solid(0x33FFFFFF);
    private readonly PetState _pet;
    private readonly PetKind _kind;
    private readonly Action<PetAction> _act;

    public PetCarePopup(PetState pet, PetKind kind, Action<PetAction> act)
    {
        _pet = pet;
        _kind = kind;
        _act = act;
        StaysOpen = false;
        AllowsTransparency = true;
        PopupAnimation = PopupAnimation.Fade;
        VerticalOffset = -8;
        Build();
    }

    private void Build()
    {
        var stack = new StackPanel { Width = 240 };
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        head.Children.Add(new Image { Source = Sprites.Get(_kind.Sprite), Width = 44, Height = 44, Margin = new Thickness(0, 0, 10, 0) });
        var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(new TextBlock { Text = _pet.Name, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
        names.Children.Add(new TextBlock { Text = $"{PetCare.Mood(_pet)} · ngày thứ {PetCare.AgeDays(_pet, DateTimeOffset.Now)}", FontSize = 12, Foreground = Dim });
        head.Children.Add(names);
        stack.Children.Add(head);

        stack.Children.Add(Bar("No bụng", _pet.Food, 0xFFE08A3C));
        stack.Children.Add(Bar("Vui vẻ", _pet.Joy, 0xFFE4577A));
        stack.Children.Add(Bar("Khoẻ khoắn", _pet.Rest, 0xFF4C9BD6));

        var buttons = new UniformGrid { Columns = 4, Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(Button("Cho ăn", "meat-on-bone", PetAction.Feed));
        buttons.Children.Add(Button("Chơi", "tennis", PetAction.Play));
        buttons.Children.Add(Button("Vuốt ve", "red-heart", PetAction.Stroke));
        buttons.Children.Add(Button(_pet.Asleep ? "Gọi dậy" : "Cho ngủ", "zzz", PetAction.Sleep));
        stack.Children.Add(buttons);

        Child = new Border { Background = Panel, CornerRadius = new CornerRadius(14), Padding = new Thickness(14), Child = stack };
    }

    private static UIElement Bar(string label, double value, uint color)
    {
        var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        row.Children.Add(new TextBlock { Text = label, Width = 84, FontSize = 12, Foreground = Brushes.White });
        var track = new Grid { Height = 7, VerticalAlignment = VerticalAlignment.Center };
        track.Children.Add(new Border { Background = Track, CornerRadius = new CornerRadius(4) });
        track.Children.Add(new Border
        {
            Background = ThemeBrushes.Solid(color), CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left,
            Width = Math.Max(6, 140 * value / 100),
        });
        row.Children.Add(track);
        return row;
    }

    private Button Button(string text, string sprite, PetAction action)
    {
        var content = new StackPanel();
        content.Children.Add(new Image { Source = Sprites.Get(sprite), Width = 22, Height = 22 });
        content.Children.Add(new TextBlock { Text = text, FontSize = 11, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) });
        var b = new Button { Content = content, Margin = new Thickness(2), Padding = new Thickness(2, 6, 2, 6), Background = Track, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand };
        b.Click += (_, _) => { _act(action); Build(); };
        return b;
    }
}
