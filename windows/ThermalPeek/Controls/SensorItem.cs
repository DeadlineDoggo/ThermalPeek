using System.Windows;
using System.Windows.Media;
using ThermalPeek.Core;
using ThermalPeek.Rendering;

namespace ThermalPeek.Controls;

// One sensor: tag, chosen gauge and temperature (port of SensorItem.qml). Drawn directly, no templates.
public sealed class SensorItem : FrameworkElement
{
    sealed record Part(Size Size, Action<DrawingContext, Rect> Draw);

    Settings cfg = new();
    SensorEntry entry = new();
    SensorInfo? info;
    Reading reading;

    public double SizeOverride { get; set; }     // desktop grid: gauge size from the cell, 0 = configured size
    public double LabelMaxWidth { get; set; }    // desktop grid: widest the name may be
    public bool ShowNameLine { get; set; }       // the full sensor name under the gauge (desktop only)

    public string SensorId => entry.SensorId;

    public void Update(Settings cfg, SensorEntry entry, SensorInfo? info)
    {
        this.cfg = cfg;
        this.entry = entry;
        this.info = info;
        reading = new Reading(info?.Celsius ?? double.NaN, cfg);
        // Missing sensor (e.g. dGPU powered off): hidden, but it stays in the settings
        Visibility = reading.Valid ? Visibility.Visible : Visibility.Collapsed;
        ToolTip = $"{TagText} – {info?.FullName ?? entry.Name}";
        InvalidateMeasure();
        InvalidateVisual();
    }

    string Glyph => entry.Icon is "auto" or ""
        ? (info != null ? Tags.AutoIcon(info) : Tags.AutoIcon(entry.SensorId)) : entry.Icon;

    string TagText => entry.Tag.Length > 0 ? entry.Tag : info != null ? Tags.AutoTag(info) : Tags.AutoTag(entry.SensorId, entry.Name);

    double Ppd => VisualTreeHelper.GetDpi(this).PixelsPerDip;

    // ---- layout ----

    sealed class Layout
    {
        public Size Size;
        public readonly List<(Rect Box, Part Part)> Items = [];
    }

    Layout? layout;

    protected override Size MeasureOverride(Size available)
    {
        layout = Build();
        return layout.Size;
    }

    Layout Build()
    {
        var ppd = Ppd;
        var fg = Look.Foreground(cfg);
        var fontPx = Look.FontPx(cfg);
        var px = Math.Round(SizeOverride > 0 ? SizeOverride : cfg.GaugeSize);

        // gauge block: parts stacked vertically and centred
        var parts = GaugeParts(px, fg, fontPx, ppd);
        var spacing = cfg.DisplayMode == "fire" ? 0 : 4;
        var blockW = parts.Max(p => p.Size.Width);
        var blockH = parts.Sum(p => p.Size.Height) + spacing * Math.Max(0, parts.Count - 1);

        Part? tag = null;
        if (cfg.ShowTag && TagText.Length > 0)
            tag = TextPart(Look.Text(TagText, Math.Max(9, fontPx * 0.85), fg, true, ppd, 0.75));

        var pos = cfg.TagPosition;
        var vert = pos is "top" or "bottom";
        var ts = cfg.TagSpacing;
        double w, h, bx, by;
        Rect tagBox = default;
        if (tag == null)
        {
            (w, h, bx, by) = (blockW, blockH, 0, 0);
        }
        else if (vert)
        {
            w = Math.Max(blockW, tag.Size.Width);
            h = blockH + ts + tag.Size.Height;
            bx = (w - blockW) / 2;
            by = pos == "top" ? tag.Size.Height + ts : 0;
            tagBox = new Rect((w - tag.Size.Width) / 2, pos == "top" ? 0 : blockH + ts, tag.Size.Width, tag.Size.Height);
        }
        else
        {
            w = blockW + ts + tag.Size.Width;
            h = Math.Max(blockH, tag.Size.Height);
            bx = pos == "left" ? tag.Size.Width + ts : 0;
            by = (h - blockH) / 2;
            tagBox = new Rect(pos == "left" ? 0 : blockW + ts, (h - tag.Size.Height) / 2, tag.Size.Width, tag.Size.Height);
        }

        var l = new Layout();
        if (tag != null) l.Items.Add((tagBox, tag));
        var y = by;
        foreach (var p in parts)
        {
            l.Items.Add((new Rect(bx + (blockW - p.Size.Width) / 2, y, p.Size.Width, p.Size.Height), p));
            y += p.Size.Height + spacing;
        }

        // full sensor name under everything (desktop grid)
        if (ShowNameLine && cfg.ShowName)
        {
            var name = info?.FullName ?? entry.Name;
            var t = Look.Text(name, Math.Max(9, fontPx * 0.85), fg, false, ppd, 0.7);
            t.MaxTextWidth = LabelMaxWidth > 0 ? LabelMaxWidth : Math.Max(px * 1.6, 60);
            t.MaxLineCount = 1;
            t.Trimming = TextTrimming.CharacterEllipsis;
            var np = TextPart(t);
            var nw = Math.Max(w, np.Size.Width);
            // re-centre what is already placed when the name is the widest thing
            if (nw > w)
                for (int i = 0; i < l.Items.Count; i++)
                    l.Items[i] = (Rect.Offset(l.Items[i].Box, (nw - w) / 2, 0), l.Items[i].Part);
            l.Items.Add((new Rect((nw - np.Size.Width) / 2, h + 4, np.Size.Width, np.Size.Height), np));
            w = nw;
            h += 4 + np.Size.Height;
        }

        l.Size = new Size(Math.Ceiling(w), Math.Ceiling(h));
        return l;
    }

    List<Part> GaugeParts(double px, Color fg, double fontPx, double ppd)
    {
        var r = reading;
        var track = Look.Brush(fg, 0.15);
        var level = Look.Brush(r.LevelColor);
        var parts = new List<Part>();
        Part Temp() => TextPart(Look.Text(r.Text, fontPx, fg, true, ppd));

        switch (cfg.DisplayMode)
        {
            case "circle":
                parts.Add(new(new Size(px, px), (dc, b) =>
                {
                    var lw = Math.Max(3, px * 0.1);
                    var c = new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
                    Shapes.DrawArc(dc, c, px / 2 - lw / 2, lw, r.Fraction, track, level);
                    if (!cfg.ShowTemp) return;
                    var t = Look.Text(r.Text, Math.Max(8, px * 0.28), fg, true, ppd);
                    dc.DrawText(t, new Point(c.X - t.Width / 2, c.Y - t.Height / 2));
                }));
                break;
            case "topbar":
                parts.Add(Bar(px * 1.6, Math.Max(6, px * 0.18)));
                if (cfg.ShowTemp) parts.Add(Temp());
                break;
            case "line":
                if (cfg.ShowTemp) parts.Add(Temp());
                parts.Add(Bar(px * 1.6, 2));
                break;
            case "fire":
                parts.Add(new(new Size(px, px), (dc, b) => Shapes.DrawFire(dc, r.Level, b)));
                if (cfg.ShowTemp) parts.Add(Temp());
                break;
            case "icon":
                var glyph = Glyph;
                var aspect = Shapes.Aspect(glyph);
                var gw = px * Math.Min(aspect, 1.5);
                var baseBrush = Look.Brush(Look.Parse(cfg.IconColor, Colors.Gray));
                var fillBrush = Look.Brush(r.FillColor);
                parts.Add(new(new Size(gw, gw / aspect), (dc, b) =>
                    Shapes.DrawGlyph(dc, glyph, b, baseBrush, fillBrush, r.Fraction, cfg.FillDirection != "side")));
                if (cfg.ShowTemp) parts.Add(Temp());
                break;
            default: // text
                parts.Add(TextPart(Look.Text(r.Text, Math.Max(10, px * 0.45), r.LevelColor, true, ppd)));
                break;
        }
        return parts;

        Part Bar(double w, double h) => new(new Size(w, h), (dc, b) => Shapes.DrawBar(dc, b, r.Fraction, track, level));
    }

    static Part TextPart(FormattedText t) =>
        new(new Size(t.WidthIncludingTrailingWhitespace, t.Height), (dc, b) => dc.DrawText(t, b.TopLeft));

    protected override void OnRender(DrawingContext dc)
    {
        if (layout == null || !reading.Valid) return;
        // centre inside whatever room the parent gave us
        var ox = Math.Round((RenderSize.Width - layout.Size.Width) / 2);
        var oy = Math.Round((RenderSize.Height - layout.Size.Height) / 2);
        dc.PushTransform(new TranslateTransform(ox, oy));
        foreach (var (box, part) in layout.Items) part.Draw(dc, box);
        dc.Pop();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        InvalidateMeasure();
        InvalidateVisual();
    }
}
