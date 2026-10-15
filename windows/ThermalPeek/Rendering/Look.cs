using System.Windows.Media;
using ThermalPeek.Core;

namespace ThermalPeek.Rendering;

// Level logic of SensorItem.qml: thresholds -> level 1..5 -> colour, bar fraction, text
public readonly struct Reading(double celsius, Settings cfg)
{
    public double Celsius { get; } = celsius;
    public bool Valid => !double.IsNaN(Celsius);

    // one level for each threshold passed
    public int Level
    {
        get
        {
            if (!Valid) return 1;
            var l = 1;
            foreach (var t in cfg.Thresholds) if (Celsius >= t) l++;
            return Math.Min(5, l);
        }
    }

    public double Fraction => Valid
        ? Math.Clamp((Celsius - cfg.MinTemp) / Math.Max(1, cfg.MaxTemp - cfg.MinTemp), 0, 1) : 0;

    public Color LevelColor => Look.Parse(cfg.LevelColors.ElementAtOrDefault(Level - 1), Colors.Red);

    public Color FillColor => cfg.FillColorMode == "custom" ? Look.Parse(cfg.FillColor, Colors.OrangeRed) : LevelColor;

    public string Number => !Valid ? "–" : Math.Round(cfg.Fahrenheit ? Celsius * 9 / 5 + 32 : Celsius).ToString("0");

    public string Text => !Valid ? "–" : Number + (cfg.Fahrenheit ? "°F" : "°C");
}

public static class Look
{
    public static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");
    public static readonly Typeface Regular = new(Font, System.Windows.FontStyles.Normal, System.Windows.FontWeights.Normal, System.Windows.FontStretches.Normal);
    public static readonly Typeface Bold = new(Font, System.Windows.FontStyles.Normal, System.Windows.FontWeights.SemiBold, System.Windows.FontStretches.Normal);

    // Same palette as TempChart.qml
    public static readonly Color[] Series = [.. new[] { "#3daee9", "#4cd964", "#ffa43a", "#c678dd", "#ff5a5f", "#f5e050", "#1abc9c", "#e91e63" }.Select(c => Parse(c, Colors.Gray))];

    public static Color Parse(string? hex, Color fallback)
    {
        try { return hex is { Length: > 0 } ? (Color)ColorConverter.ConvertFromString(hex) : fallback; }
        catch (FormatException) { return fallback; }
    }

    public static SolidColorBrush Brush(Color c, double opacity = 1)
    {
        var b = new SolidColorBrush(Color.FromArgb((byte)Math.Round(c.A * opacity), c.R, c.G, c.B));
        b.Freeze();
        return b;
    }

    public static double FontPx(Settings cfg) => cfg.FontSize > 0 ? cfg.FontSize : 12;

    // Text colour: custom or the Windows app theme
    public static Color Foreground(Settings cfg) =>
        cfg.UseCustomTextColor ? Parse(cfg.TextColor, Colors.White) : SystemIntegration.AppsLight ? Color.FromRgb(0x1b, 0x1b, 0x1b) : Colors.White;

    // Card behind the floating bar / desktop widget
    public static Color Card => SystemIntegration.AppsLight ? Color.FromRgb(0xf3, 0xf3, 0xf3) : Color.FromRgb(0x20, 0x20, 0x20);

    public static FormattedText Text(string s, double size, Color color, bool bold, double pixelsPerDip, double opacity = 1) =>
        new(s, System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight,
            bold ? Bold : Regular, Math.Max(1, size), Brush(color, opacity), pixelsPerDip);
}
