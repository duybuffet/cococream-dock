using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CococreamDock.Services;
using CococreamDock.ViewModels;

namespace CococreamDock.Views;

/// <summary>Chuột trái, chuột phải, kéo thả trên dock.</summary>
public partial class DockWindow
{
    private void OnAppClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not AppItem item) return;
        Dock.Click(item);
        Dock.Refresh();
    }

    private void OnAppRightClick(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not AppItem item) return;
        e.Handled = true;
        var menu = new ContextMenu();
        menu.Items.Add(Item("Mở cửa sổ mới", () => Dock.NewWindow(item)));
        menu.Items.Add(Item(item.IsPinned ? "Bỏ ghim khỏi dock" : "Ghim vào dock", () => Dock.TogglePin(item)));
        if (item.IsPinned)
        {
            menu.Items.Add(Item("Dời sang trái", () => Dock.Move(item, -1)));
            menu.Items.Add(Item("Dời sang phải", () => Dock.Move(item, 1)));
        }
        if (item.IsRunning) menu.Items.Add(Item("Đóng tất cả cửa sổ", () => Dock.CloseAll(item)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Cài đặt…", () => SettingsRequested?.Invoke()));
        Open(menu, (UIElement)sender);
    }

    private void OnBodyRightClick(object sender, MouseButtonEventArgs e)
    {
        var menu = new ContextMenu();
        menu.Items.Add(Item("Cài đặt…", () => SettingsRequested?.Invoke()));
        menu.Items.Add(Item(_config.PetsHidden ? "Hiện thú nuôi" : "Ẩn thú nuôi", () => { _config.PetsHidden = !_config.PetsHidden; _save(); _pets.Sync(); }));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Thoát Cococream Dock", () => ExitRequested?.Invoke()));
        Open(menu, (UIElement)sender);
    }

    private void OnRecycleBin(object sender, RoutedEventArgs e) => AppActions.OpenRecycleBin();

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        foreach (var f in files) Dock.PinPath(f);
        Dock.Refresh();
    }

    private void Open(ContextMenu menu, UIElement target)
    {
        Activate();   // menu chỉ tự đóng khi bấm ra ngoài nếu cửa sổ đang được kích hoạt
        menu.PlacementTarget = target;
        menu.IsOpen = true;
    }

    private MenuItem Item(string header, Action action)
    {
        var m = new MenuItem { Header = header };
        m.Click += (_, _) => { action(); Dock.Refresh(); };
        return m;
    }
}
