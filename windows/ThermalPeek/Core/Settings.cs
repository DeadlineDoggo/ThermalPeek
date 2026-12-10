using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ThermalPeek.Core;

// One selected sensor (same fields as the "sensors" JSON of the Plasma widget)
public sealed class SensorEntry
{
    public string SensorId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Tag { get; set; } = "";
    public string Icon { get; set; } = "auto";
}

// Mirrors contents/config/main.xml of the Plasma widget, plus Windows-only options at the end
public sealed class Settings
{
    public List<SensorEntry> Sensors { get; set; } = [];
    public string DisplayMode { get; set; } = "circle";   // circle, topbar, line, fire, icon, text
    public bool ShowTag { get; set; } = true;
    public string TagPosition { get; set; } = "top";      // top, bottom, left, right
    public int ItemSpacing { get; set; } = 8;
    public int TagSpacing { get; set; } = 4;
    public bool ShowTemp { get; set; } = true;
    public string IconColor { get; set; } = "#8a93a8";
    public string FillColorMode { get; set; } = "level";  // level, custom
    public string FillColor { get; set; } = "#ff7043";
    public string FillDirection { get; set; } = "up";     // up, side
    public string DesktopMode { get; set; } = "graph";    // graph, grid
    public bool ShowTitle { get; set; } = true;
    public int GraphMinutes { get; set; } = 5;
    public bool GraphFill { get; set; } = true;
    public int GridColumns { get; set; } = 0;              // 0 = automatic
    public bool ScaleGauges { get; set; } = true;
    public bool ShowName { get; set; } = true;
    public bool Fahrenheit { get; set; } = false;
    public int UpdateRate { get; set; } = 2;
    public int MinTemp { get; set; } = 20;
    public int MaxTemp { get; set; } = 100;
    public List<int> Thresholds { get; set; } = [45, 60, 75, 90];
    public List<string> LevelColors { get; set; } = ["#4caf50", "#cddc39", "#ffc107", "#ff7043", "#e53935"];
    public bool UseCustomTextColor { get; set; } = false;
    public string TextColor { get; set; } = "#ffffff";
    public int FontSize { get; set; } = 0;                 // 0 = system default
    public int GaugeSize { get; set; } = 48;
    public bool LogEnabled { get; set; } = false;          // log dangerous temperatures (event log)
    public int LogThreshold { get; set; } = 90;            // °C, always Celsius
    public int LogInterval { get; set; } = 60;             // s between entries while still hot

    // ---- Windows only ----
    public bool TrayIcons { get; set; } = true;            // one notification-area icon per sensor
    public string TrayMode { get; set; } = "text";         // text, circle, bar, fire, icon
    public bool TrayShowTag { get; set; } = true;          // show the sensor tag (CPU, GPU …) as its own tray icon
    public string TrayTagPosition { get; set; } = "left";  // left = tag icon before the value icon, right = after
    public string TrayFillDirection { get; set; } = "up";  // up, side (hardware icon mode)
    public bool TrayBackground { get; set; } = false;      // dark rounded plate behind the tray icon
    public bool ShowBar { get; set; } = true;              // floating bar (the "panel")
    public bool BarVertical { get; set; } = false;
    public bool BarTopmost { get; set; } = true;
    public bool BarLocked { get; set; } = false;
    public int BarOpacity { get; set; } = 70;              // background opacity, %
    public double BarLeft { get; set; } = double.NaN;
    public double BarTop { get; set; } = double.NaN;
    public bool ShowDesktop { get; set; } = false;         // desktop widget (graph / grid)
    public bool DesktopLocked { get; set; } = false;
    public int DesktopOpacity { get; set; } = 70;
    public double DesktopLeft { get; set; } = double.NaN;
    public double DesktopTop { get; set; } = double.NaN;
    public double DesktopWidth { get; set; } = 360;
    public double DesktopHeight { get; set; } = 280;

    public Settings Clone() => JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(this, Store.Json), Store.Json)!;

    public static class Store
    {
        internal static readonly JsonSerializerOptions Json = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        };

        public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ThermalPeek");
        public static string FilePath => Path.Combine(Dir, "settings.json");

        public static Settings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return Normalize(JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new());
            }
            catch (Exception)
            {
                // Broken file: keep a copy and start from the defaults
                try { File.Copy(FilePath, FilePath + ".bak", true); } catch (IOException) { }
            }
            return new Settings();
        }

        public static void Save(Settings s)
        {
            Directory.CreateDirectory(Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Json));
            File.Move(tmp, FilePath, true);
        }

        // Old or hand-edited files may miss list entries
        static Settings Normalize(Settings s)
        {
            var d = new Settings();
            if (s.Thresholds is not { Count: 4 }) s.Thresholds = d.Thresholds;
            if (s.LevelColors is not { Count: 5 }) s.LevelColors = d.LevelColors;
            s.Sensors ??= [];
            s.UpdateRate = Math.Max(1, s.UpdateRate);
            s.LogThreshold = Math.Clamp(s.LogThreshold, 30, 150);
            s.LogInterval = Math.Clamp(s.LogInterval, 5, 3600);
            return s;
        }
    }
}
