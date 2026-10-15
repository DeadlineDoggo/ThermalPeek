using System.Windows;
using System.Windows.Controls;
using ThermalPeek.Controls;
using ThermalPeek.Core;
using ThermalPeek.Rendering;

namespace ThermalPeek.Views;

// Floating bar: the stand-in for the Plasma panel (Windows 11 has no taskbar widget API).
// A row (or column) of compact gauges that can sit anywhere, e.g. right above the taskbar.
public sealed class BarWindow : CardWindow
{
    readonly StackPanel stack = new();
    readonly TextBlock empty = new() { Text = "Thermal Peek: no sensors", Margin = new Thickness(4, 2, 4, 2) };
    readonly Grid host = new();

    public BarWindow(App app) : base(app)
    {
        Title = "Thermal Peek bar";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        host.Children.Add(stack);
        host.Children.Add(empty);
        Card.Child = host;
        Card.Padding = new Thickness(8, 6, 8, 6);
        Loaded += (_, _) => Place();
        // The content changes size (sensors appear, mode changes): until the user moves the bar
        // keep it anchored to the corner, so it never grows under the taskbar
        SizeChanged += (_, _) => { if (double.IsNaN(App.Settings.BarLeft)) Place(); };
    }

    protected override bool Locked => App.Settings.BarLocked;

    protected override void SavePosition() => App.Edit(s => { s.BarLeft = Left; s.BarTop = Top; }, apply: false);

    protected override void AddMenuItems(ContextMenu m)
    {
        m.Items.Add(Check("Vertical", () => App.Settings.BarVertical, () => App.Toggle(s => s.BarVertical = !s.BarVertical)));
        m.Items.Add(Check("Always on top", () => App.Settings.BarTopmost, () => App.Toggle(s => s.BarTopmost = !s.BarTopmost)));
        m.Items.Add(Check("Lock position", () => App.Settings.BarLocked, () => App.Toggle(s => s.BarLocked = !s.BarLocked)));
        m.Items.Add(Item("Hide bar", () => App.Toggle(s => s.ShowBar = false)));
    }

    void Place()
    {
        var cfg = App.Settings;
        // default: bottom-right corner of the work area, just above the taskbar
        PlaceAt(cfg.BarLeft, cfg.BarTop, () =>
        {
            var wa = SystemParameters.WorkArea;
            return new Point(wa.Right - ActualWidth - 12, wa.Bottom - ActualHeight - 12);
        });
    }

    public void Refresh(Settings cfg, SensorService svc)
    {
        Topmost = cfg.BarTopmost;
        ApplyCard(cfg, cfg.BarOpacity);
        stack.Orientation = cfg.BarVertical ? Orientation.Vertical : Orientation.Horizontal;
        Sync(stack, cfg, svc, () => new SensorItem());

        var half = cfg.ItemSpacing / 2.0;
        foreach (var i in stack.Children.OfType<SensorItem>())
            i.Margin = cfg.BarVertical ? new Thickness(0, half, 0, half) : new Thickness(half, 0, half, 0);

        var any = stack.Children.OfType<SensorItem>().Any(i => i.Visibility == Visibility.Visible);
        empty.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        empty.Foreground = Look.Brush(Look.Foreground(cfg));
        empty.Text = cfg.Sensors.Count == 0 ? "Thermal Peek: no sensors selected" : svc.Ready ? "Thermal Peek: sensors not available" : "Thermal Peek: reading sensors…";
    }
}
