using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ThermalPeek.Controls;
using ThermalPeek.Core;
using ThermalPeek.Rendering;

namespace ThermalPeek.Views;

// Borderless, rounded, semi-transparent window shared by the floating bar and the desktop widget
public abstract class CardWindow : Window
{
    protected readonly App App;
    protected readonly Border Card = new() { CornerRadius = new CornerRadius(8) };

    protected CardWindow(App app)
    {
        App = app;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        UseLayoutRounding = true;
        Content = Card;
        MouseLeftButtonDown += (_, e) =>
        {
            if (Locked || e.ButtonState != MouseButtonState.Pressed) return;
            var (x, y) = (Left, Top);
            DragMove();
            if (Left != x || Top != y) SavePosition();
        };
        SourceInitialized += (_, _) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
        ContextMenu = BuildMenu();
    }

    protected abstract bool Locked { get; }
    protected abstract void SavePosition();
    protected abstract void AddMenuItems(ContextMenu menu);

    ContextMenu BuildMenu()
    {
        var m = new ContextMenu();
        m.Items.Add(Item("Settings…", () => App.ShowSettings(), bold: true));
        m.Items.Add(new Separator());
        AddMenuItems(m);
        m.Items.Add(new Separator());
        m.Items.Add(Item("Exit", () => App.Quit()));
        return m;
    }

    protected static MenuItem Item(string header, Action click, bool bold = false)
    {
        var i = new MenuItem { Header = header, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
        i.Click += (_, _) => click();
        return i;
    }

    protected static MenuItem Check(string header, Func<bool> get, Action toggle)
    {
        var i = new MenuItem { Header = header, IsCheckable = true };
        i.Loaded += (_, _) => i.IsChecked = get();
        i.Click += (_, _) => toggle();
        return i;
    }

    protected void ApplyCard(Settings cfg, int opacityPercent)
    {
        var fg = Look.Foreground(cfg);
        Card.Background = Look.Brush(Look.Card, Math.Clamp(opacityPercent, 0, 100) / 100.0);
        Card.BorderBrush = Look.Brush(fg, opacityPercent > 0 ? 0.08 : 0);
        Card.BorderThickness = new Thickness(1);
    }

    // Keep the existing SensorItems (in order) and only update them, so the window doesn't flicker
    protected static void Sync(Panel panel, Settings cfg, SensorService svc, Func<SensorItem> make)
    {
        var items = panel.Children.OfType<SensorItem>().ToList();
        if (!items.Select(i => i.SensorId).SequenceEqual(cfg.Sensors.Select(s => s.SensorId)))
        {
            panel.Children.Clear();
            items = [.. cfg.Sensors.Select(_ => make())];
            foreach (var i in items) panel.Children.Add(i);
        }
        for (int k = 0; k < items.Count; k++)
        {
            svc.Current.TryGetValue(cfg.Sensors[k].SensorId, out var info);
            items[k].Update(cfg, cfg.Sensors[k], info);
        }
    }

    // Saved position, clamped back onto a screen (monitors may have changed since)
    protected void PlaceAt(double left, double top, Func<Point> fallback)
    {
        var vs = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                          SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (double.IsNaN(left) || double.IsNaN(top) || !vs.IntersectsWith(new Rect(left, top, 40, 40)))
        {
            var p = fallback();
            (left, top) = (p.X, p.Y);
        }
        Left = left;
        Top = top;
    }
}
