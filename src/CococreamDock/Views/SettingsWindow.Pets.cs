using System.Windows;
using System.Windows.Controls;
using CococreamDock.Core.Pets;
using CococreamDock.Services;

namespace CococreamDock.Views;

public partial class SettingsWindow
{
    /// <summary>Danh sách thú đang nuôi (đổi tên, trả về) và các loài có thể nhận nuôi.</summary>
    private void BuildPets()
    {
        PetList.Children.Clear();
        Adopt.Children.Clear();
        if (_config.Pets.Count == 0)
            PetList.Children.Add(new TextBlock { Text = "Chưa nuôi bạn nào. Chọn một bạn bên dưới nhé.", Foreground = System.Windows.Media.Brushes.Gray });

        foreach (var pet in _config.Pets.ToList())
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            row.Children.Add(new Image { Source = Sprites.Get(PetKinds.Find(pet.Kind).Sprite), Width = 36, Height = 36, Margin = new Thickness(0, 0, 10, 0) });
            var release = new Button { Content = "Trả về nhà", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(8, 0, 0, 0) };
            release.Click += (_, _) =>
            {
                if (MessageBox.Show(this, $"Trả {pet.Name} về nhà?", "Cococream Dock", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                _config.Pets.Remove(pet);
                Change(() => { });
                BuildPets();
            };
            DockPanel.SetDock(release, Dock.Right);
            row.Children.Add(release);
            var name = new TextBox { Text = pet.Name, Padding = new Thickness(4), VerticalContentAlignment = VerticalAlignment.Center, MaxLength = 24 };
            name.LostFocus += (_, _) =>
            {
                var n = name.Text.Trim();
                if (n.Length == 0 || n == pet.Name) { name.Text = pet.Name; return; }
                Change(() => pet.Name = n);
            };
            row.Children.Add(name);
            PetList.Children.Add(row);
        }

        bool full = _config.Pets.Count >= PetCare.MaxPets;
        foreach (var kind in PetKinds.All)
        {
            var content = new StackPanel { Width = 76 };
            content.Children.Add(new Image { Source = Sprites.Get(kind.Sprite), Width = 44, Height = 44 });
            content.Children.Add(new TextBlock { Text = kind.Title, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) });
            var b = new Button { Content = content, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(4, 8, 4, 8), IsEnabled = !full };
            b.Click += (_, _) =>
            {
                if (_config.Pets.Count >= PetCare.MaxPets) return;
                _config.Pets.Add(PetCare.Adopt(kind));
                Change(() => { });
                BuildPets();
            };
            Adopt.Children.Add(b);
        }
    }
}
