using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using ThermalPeek.Controls;
using ThermalPeek.Core;
using ThermalPeek.Rendering;

namespace ThermalPeek.Views;

// Desktop widget: resizable card pinned under all other windows, with a history graph or a
// zoomed-in gauge grid (port of DesktopView.qml)
public sealed class DesktopWindow : CardWindow
{
    readonly TextBlock title = new() { Text = "Thermal Peek", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
    readonly TextBlock empty = new() { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TempChart chart = new();
    readonly UniformGrid grid = new();
    readonly Grid area = new();
    Settings? lastCfg;
    SensorService? lastSvc;

    public DesktopWindow(App app) : base(app)
    {
        Title = "Thermal Peek desktop";
        MinWidth = 160;
        MinHeight = 120;
        var root = new DockPanel();
        DockPanel.SetDock(title, Dock.Top);
        root.Children.Add(title);
        area.Children.Add(chart);
        area.Children.Add(grid);
        area.Children.Add(empty);
        root.Children.Add(area);
        Card.Child = root;
        Card.Padding = new Thickness(10, 8, 10, 10);

        var cfg = App.Settings;
        Width = Math.Max(MinWidth, cfg.DesktopWidth);
        Height = Math.Max(MinHeight, cfg.DesktopHeight);
        // default: top-right corner of the work area
        PlaceAt(cfg.DesktopLeft, cfg.DesktopTop, () =>
        {
            var wa = SystemParameters.WorkArea;
            return new Point(wa.Right - Width - 24, wa.Top + 24);
        });
        SizeChanged += (_, _) =>
        {
            if (lastCfg != null && lastSvc != null) LayoutGrid(lastCfg, lastSvc);
        };
        // resizing with the grip ends here
        PreviewMouseLeftButtonUp += (_, _) => SavePosition();
        SourceInitialized += (_, _) => PinToDesktop();
    }

    protected override bool Locked => App.Settings.DesktopLocked;

    protected override void SavePosition()
    {
        if (!IsLoaded) return;
        App.Edit(s => { s.DesktopLeft = Left; s.DesktopTop = Top; s.DesktopWidth = ActualWidth; s.DesktopHeight = ActualHeight; }, apply: false);
    }

    protected override void AddMenuItems(ContextMenu m)
    {
        m.Items.Add(Check("Graph", () => App.Settings.DesktopMode == "graph", () => App.Toggle(s => s.DesktopMode = "graph")));
        m.Items.Add(Check("Gauge grid", () => App.Settings.DesktopMode == "grid", () => App.Toggle(s => s.DesktopMode = "grid")));
        m.Items.Add(new Separator());
        m.Items.Add(Check("Lock position and size", () => App.Settings.DesktopLocked, () => App.Toggle(s => s.DesktopLocked = !s.DesktopLocked)));
        m.Items.Add(Item("Hide desktop widget", () => App.Toggle(s => s.ShowDesktop = false)));
    }

    // Stay below every normal window, and survive "Show desktop" (Win+D) by being owned by the
    // desktop (Progman) window
    void PinToDesktop()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var progman = Native.FindWindow("Progman", null);
        if (progman != IntPtr.Zero) Native.SetWindowLongPtr(hwnd, Native.GWLP_HWNDPARENT, progman);
        HwndSource.FromHwnd(hwnd)?.AddHook(KeepAtBottom);
    }

    static IntPtr KeepAtBottom(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_WINDOWPOSCHANGING)
        {
            var pos = Marshal.PtrToStructure<Native.WINDOWPOS>(lParam);
            if ((pos.flags & Native.SWP_NOZORDER) == 0)
            {
                pos.hwndInsertAfter = Native.HWND_BOTTOM;
                Marshal.StructureToPtr(pos, lParam, false);
            }
        }
        return IntPtr.Zero;
    }

    public void Refresh(Settings cfg, SensorService svc)
    {
        lastCfg = cfg;
        lastSvc = svc;
        var fg = Look.Brush(Look.Foreground(cfg));
        ApplyCard(cfg, cfg.DesktopOpacity);
        ResizeMode = cfg.DesktopLocked ? ResizeMode.NoResize : ResizeMode.CanResizeWithGrip;

        title.Visibility = cfg.ShowTitle ? Visibility.Visible : Visibility.Collapsed;
        title.Foreground = fg;
        title.FontSize = Look.FontPx(cfg) * 1.3;

        var anyValid = cfg.Sensors.Any(s => svc.Current.ContainsKey(s.SensorId));
        empty.Foreground = fg;
        empty.Text = cfg.Sensors.Count == 0 ? "No sensors. Right-click → Settings…" : svc.Ready ? "The selected sensors are not available." : "Reading sensors…";
        empty.Visibility = anyValid ? Visibility.Collapsed : Visibility.Visible;

        var isGrid = cfg.DesktopMode == "grid";
        chart.Visibility = !isGrid && anyValid ? Visibility.Visible : Visibility.Collapsed;
        grid.Visibility = isGrid && anyValid ? Visibility.Visible : Visibility.Collapsed;

        if (isGrid) LayoutGrid(cfg, svc);
        else chart.Update(cfg, cfg.Sensors, svc);
    }

    void LayoutGrid(Settings cfg, SensorService svc)
    {
        if (cfg.DesktopMode != "grid") return;

        // cells hold a frame with the SensorItem in it
        var cells = grid.Children.OfType<Border>().ToList();
        if (!cells.Select(c => ((SensorItem)c.Child).SensorId).SequenceEqual(cfg.Sensors.Select(s => s.SensorId)))
        {
            grid.Children.Clear();
            cells = [.. cfg.Sensors.Select(_ => new Border { Margin = new Thickness(3), CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Child = new SensorItem { ShowNameLine = true } })];
            foreach (var c in cells) grid.Children.Add(c);
        }

        var fgColor = Look.Foreground(cfg);
        foreach (var (c, e) in cells.Zip(cfg.Sensors))
        {
            svc.Current.TryGetValue(e.SensorId, out var info);
            c.Background = Look.Brush(fgColor, 0.05);
            c.BorderBrush = Look.Brush(fgColor, 0.10);
            c.Visibility = info != null ? Visibility.Visible : Visibility.Collapsed;
        }

        var n = Math.Max(1, cells.Count(c => c.Visibility == Visibility.Visible));
        var w = area.ActualWidth > 0 ? area.ActualWidth : Width - 20;
        var h = area.ActualHeight > 0 ? area.ActualHeight : Height - 40;
        var cols = cfg.GridColumns > 0
            ? Math.Min(cfg.GridColumns, n)
            : Math.Max(1, Math.Min(n, (int)Math.Floor(w / (cfg.GaugeSize * 1.5))));
        var rows = (int)Math.Ceiling(n / (double)cols);
        grid.Columns = cols;
        grid.Rows = rows;
        var cellW = w / cols - 6;
        var cellH = h / rows - 6;

        foreach (var (c, e) in cells.Zip(cfg.Sensors))
        {
            var item = (SensorItem)c.Child;
            item.LabelMaxWidth = Math.Max(40, cellW - 16);
            item.SizeOverride = cfg.ScaleGauges
                ? Math.Max(16, Math.Min(cellW * 0.75, cellH * (cfg.ShowName ? 0.5 : 0.6))) : 0;
            svc.Current.TryGetValue(e.SensorId, out var info);
            item.Update(cfg, e, info);
        }
    }
}
