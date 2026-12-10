using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using ThermalPeek.Core;
using ThermalPeek.Rendering;

namespace ThermalPeek.Views;

public partial class SettingsWindow : Window
{
    static KeyValuePair<string, string> KV(string k, string v) => new(k, v);

    public static IReadOnlyList<KeyValuePair<string, string>> IconChoices { get; } =
        [KV("auto", "Automatic"), .. Tags.Glyphs.Select(g => KV(g, g == "nvme" ? "NVMe" : g.Length <= 3 ? g.ToUpperInvariant() : char.ToUpper(g[0]) + g[1..]))];

    readonly App app;
    readonly Settings work;
    readonly ObservableCollection<SensorRow> rows = [];
    readonly ObservableCollection<SensorRow> ordered = [];
    readonly ObservableCollection<LevelRow> levels = [];
    readonly bool autostartWas;

    public SettingsWindow(App app)
    {
        this.app = app;
        InitializeComponent();
        work = app.Settings.Clone();
        DataContext = work;

        DisplayModeBox.ItemsSource = new[] { KV("circle", "Circle gauge"), KV("topbar", "Top bar"), KV("line", "Progress line"), KV("fire", "Fire icon (levels 1–5)"), KV("icon", "Hardware icon"), KV("text", "Text only") };
        TagPositionBox.ItemsSource = new[] { KV("top", "Above"), KV("bottom", "Below"), KV("left", "Left"), KV("right", "Right") };
        FillModeBox.ItemsSource = new[] { KV("level", "By level"), KV("custom", "Fixed colour") };
        FillDirectionBox.ItemsSource = new[] { KV("up", "Bottom to top"), KV("side", "Left to right") };
        DesktopModeBox.ItemsSource = new[] { KV("graph", "Temperature graph"), KV("grid", "Gauge grid") };
        TrayModeBox.ItemsSource = new[] { KV("text", "Number in level colour"), KV("circle", "Circle gauge"), KV("bar", "Number with bar"), KV("fire", "Fire icon"), KV("icon", "Hardware icon") };

        TrayTagPositionBox.ItemsSource = new[] { KV("left", "Before value"), KV("right", "After value") };
        TrayFillDirectionBox.ItemsSource = new[] { KV("up", "Bottom to top"), KV("side", "Left to right") };

        string[] names = ["Level 1 (below 1st)", "Level 2", "Level 3", "Level 4", "Level 5 (above 4th)"];
        for (int i = 0; i < 5; i++) levels.Add(new LevelRow { Label = names[i], Color = work.LevelColors[i] });
        LevelRows.ItemsSource = levels;

        BuildSensorRows();
        SensorGrid.ItemsSource = rows;
        OrderList.ItemsSource = ordered;

        AdminWarning.Visibility = SystemIntegration.IsAdmin ? Visibility.Collapsed : Visibility.Visible;
        autostartWas = SystemIntegration.AutostartEnabled;
        AutostartBox.IsChecked = autostartWas;
        AutostartBox.IsEnabled = SystemIntegration.IsAdmin;
        AutostartHint.Visibility = SystemIntegration.IsAdmin ? Visibility.Collapsed : Visibility.Visible;
        SettingsPath.Text = "Settings file: " + Settings.Store.FilePath;
        LogFallbackHint.Text = "The ThermalPeek event source is registered the first time this runs with administrator rights. "
            + "Until then entries go to " + TempLogger.FilePath;
    }

    // Every temperature sensor that exists now, plus saved ones that are missing at the moment
    void BuildSensorRows()
    {
        var current = app.Sensors.Current;
        var saved = work.Sensors.ToDictionary(s => s.SensorId);
        foreach (var info in current.Values)
            rows.Add(Row(info.Id, info.HardwareName, info.Name, info, saved.GetValueOrDefault(info.Id)));
        foreach (var e in work.Sensors.Where(s => !current.ContainsKey(s.SensorId)))
            rows.Add(Row(e.SensorId, "(not available now)", e.Name, null, e));

        // the order page starts in the saved order
        foreach (var e in work.Sensors)
            if (rows.FirstOrDefault(r => r.Id == e.SensorId) is { } r) ordered.Add(r);
        RefreshValues();
    }

    SensorRow Row(string id, string hardware, string name, SensorInfo? info, SensorEntry? saved)
    {
        var r = new SensorRow
        {
            Id = id,
            Hardware = hardware,
            Name = name,
            FullName = info?.FullName ?? saved?.Name ?? name,
            AutoTag = info != null ? Tags.AutoTag(info) : Tags.AutoTag(id, name),
            Tag = saved?.Tag ?? "",
            Icon = saved?.Icon is { Length: > 0 } ic ? ic : "auto",
        };
        r.SetShow(saved != null);
        r.ShowChanged += () =>
        {
            if (r.Show && !ordered.Contains(r)) ordered.Add(r);
            if (!r.Show) ordered.Remove(r);
        };
        return r;
    }

    public void RefreshValues()
    {
        foreach (var r in rows)
            r.Value = new Reading(app.Sensors.Celsius(r.Id), work).Text;
    }

    void Move(int delta)
    {
        if (OrderList.SelectedItem is not SensorRow r) return;
        var i = ordered.IndexOf(r);
        var j = i + delta;
        if (j < 0 || j >= ordered.Count) return;
        ordered.Move(i, j);
        OrderList.SelectedItem = r;
    }

    void Up_Click(object sender, RoutedEventArgs e) => Move(-1);
    void Down_Click(object sender, RoutedEventArgs e) => Move(1);

    bool Apply()
    {
        // Enter on a text box doesn't move the focus, so push its value first
        if (Keyboard.FocusedElement is TextBox tb) tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

        work.Sensors = [.. ordered.Select(r => new SensorEntry { SensorId = r.Id, Name = r.FullName, Tag = r.Tag.Trim(), Icon = r.Icon })];
        work.LevelColors = [.. levels.Select(l => l.Color.Trim())];
        work.Thresholds = [.. work.Thresholds.Order()];
        work.UpdateRate = Math.Clamp(work.UpdateRate, 1, 60);
        work.GraphMinutes = Math.Clamp(work.GraphMinutes, 1, 120);
        work.GaugeSize = Math.Clamp(work.GaugeSize, 12, 512);
        work.FontSize = Math.Clamp(work.FontSize, 0, 72);
        if (work.MaxTemp <= work.MinTemp) work.MaxTemp = work.MinTemp + 1;
        work.LogThreshold = Math.Clamp(work.LogThreshold, 30, 150);
        work.LogInterval = Math.Clamp(work.LogInterval, 5, 3600);
        // register the event source now, while we may have the rights, not at the first hot moment
        if (work.LogEnabled && SystemIntegration.IsAdmin) TempLogger.RegisterSource();

        // Window positions may have changed while this dialog was open
        var live = app.Settings;
        (work.BarLeft, work.BarTop) = (live.BarLeft, live.BarTop);
        (work.DesktopLeft, work.DesktopTop, work.DesktopWidth, work.DesktopHeight) = (live.DesktopLeft, live.DesktopTop, live.DesktopWidth, live.DesktopHeight);

        var auto = AutostartBox.IsChecked == true;
        if (SystemIntegration.IsAdmin && auto != SystemIntegration.AutostartEnabled && !SystemIntegration.SetAutostart(auto))
        {
            MessageBox.Show(this, "Could not change the autostart task.", "Thermal Peek", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        app.Apply(work.Clone());
        return true;
    }

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (Apply()) Close();
    }

    void Apply_Click(object sender, RoutedEventArgs e) => Apply();

    void Elevate_Click(object sender, RoutedEventArgs e)
    {
        if (SystemIntegration.RelaunchAsAdmin()) app.Quit();
    }

    // Swatch button next to a hex text box (the button's Tag is the text box)
    void PickColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: TextBox box } && PickColor(box.Text) is { } hex)
        {
            box.Text = hex;
            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }
    }

    void PickLevelColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: LevelRow row } && PickColor(row.Color) is { } hex) row.Color = hex;
    }

    string? PickColor(string current)
    {
        var c = Look.Parse(current, Colors.White);
        using var dlg = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B) };
        return dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK ? $"#{dlg.Color.R:x2}{dlg.Color.G:x2}{dlg.Color.B:x2}" : null;
    }
}

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null, params string[] also)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        foreach (var a in also) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(a));
    }
}

public sealed class SensorRow : Observable
{
    bool show;
    string tag = "", icon = "auto", value = "";

    public string Id { get; init; } = "";
    public string Hardware { get; init; } = "";
    public string Name { get; init; } = "";
    public string FullName { get; init; } = "";
    public string AutoTag { get; init; } = "";

    public event Action? ShowChanged;

    public bool Show
    {
        get => show;
        set { Set(ref show, value); ShowChanged?.Invoke(); }
    }

    public void SetShow(bool v) => show = v;

    public string Tag { get => tag; set => Set(ref tag, value ?? "", nameof(Tag), nameof(TagEmpty), nameof(OrderLabel)); }
    public bool TagEmpty => tag.Length == 0;
    public string Icon { get => icon; set => Set(ref icon, value ?? "auto"); }
    public string Value { get => value; set => Set(ref this.value, value); }
    public string OrderLabel => $"{(tag.Length > 0 ? tag : AutoTag)}  –  {FullName}";
}

public sealed class LevelRow : Observable
{
    string color = "";
    public string Label { get; init; } = "";
    public string Color { get => color; set => Set(ref color, value); }
}

public sealed class HexBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string s && s.Length > 0 ? Look.Brush(Look.Parse(s, Colors.Transparent)) : Brushes.Transparent;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
