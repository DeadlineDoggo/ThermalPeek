using System.Windows;
using System.Windows.Media;

namespace ThermalPeek.Rendering;

// Vector shapes shared with the Plasma widget: contents/icons/glyphs/*.svg and contents/icons/fire-*.svg
public static class Shapes
{
    sealed record Glyph(Rect ViewBox, Geometry Path);

    static readonly Dictionary<string, Glyph> glyphs = new()
    {
        ["bolt"] = G(10, 3, 44, 58, "M37 3L10 36h15l-4 25 33-37H39z"),
        ["cpu"] = G(5, 5, 54, 54, "M20 14h24a6 6 0 0 1 6 6v24a6 6 0 0 1 -6 6h-24a6 6 0 0 1 -6 -6v-24a6 6 0 0 1 6 -6z M25 23h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2z M28 27h8a1 1 0 0 1 1 1v8a1 1 0 0 1 -1 1h-8a1 1 0 0 1 -1 -1v-8a1 1 0 0 1 1 -1z M22 5h4v9h-4z M22 50h4v9h-4z M5 22h9v4h-9z M50 22h9v4h-9z M30 5h4v9h-4z M30 50h4v9h-4z M5 30h9v4h-9z M50 30h9v4h-9z M38 5h4v9h-4z M38 50h4v9h-4z M5 38h9v4h-9z M50 38h9v4h-9z"),
        ["gpu"] = G(0, 12, 61, 40, "M8 14h48a5 5 0 0 1 5 5v22a5 5 0 0 1 -5 5h-48a5 5 0 0 1 -5 -5v-22a5 5 0 0 1 5 -5z M12 30a10 10 0 1 0 20 0a10 10 0 1 0 -20 0z M19 30a3 3 0 1 0 6 0a3 3 0 1 0 -6 0z M32 30a10 10 0 1 0 20 0a10 10 0 1 0 -20 0z M39 30a3 3 0 1 0 6 0a3 3 0 1 0 -6 0z M8 46h22v6h-22z M0 12h3v38h-3z"),
        ["hdd"] = G(8, 6, 48, 52, "M14 6h36a6 6 0 0 1 6 6v40a6 6 0 0 1 -6 6h-36a6 6 0 0 1 -6 -6v-40a6 6 0 0 1 6 -6z M17 27a15 15 0 1 0 30 0a15 15 0 1 0 -30 0z M28 27a4 4 0 1 0 8 0a4 4 0 1 0 -8 0z M45.5 49a2.5 2.5 0 1 0 5.0 0a2.5 2.5 0 1 0 -5.0 0z M13.5 49a2.5 2.5 0 1 0 5.0 0a2.5 2.5 0 1 0 -5.0 0z M26 44h12a2 2 0 0 1 2 2v4a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-4a2 2 0 0 1 2 -2z"),
        ["motherboard"] = G(5, 5, 54, 54, "M10 5h44a5 5 0 0 1 5 5v44a5 5 0 0 1 -5 5h-44a5 5 0 0 1 -5 -5v-44a5 5 0 0 1 5 -5z M15 12h12a2 2 0 0 1 2 2v12a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-12a2 2 0 0 1 2 -2z M36 10h3v24h-3z M42 10h3v24h-3z M48 10h3v24h-3z M12 40h24a1 1 0 0 1 1 1v2a1 1 0 0 1 -1 1h-24a1 1 0 0 1 -1 -1v-2a1 1 0 0 1 1 -1z M45 38h6a2 2 0 0 1 2 2v6a2 2 0 0 1 -2 2h-6a2 2 0 0 1 -2 -2v-6a2 2 0 0 1 2 -2z M9 53a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z M51 53a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z"),
        ["nvme"] = G(2, 18, 58, 28, "M11 18h46a3 3 0 0 1 3 3v22a3 3 0 0 1 -3 3h-46a3 3 0 0 1 -3 -3v-22a3 3 0 0 1 3 -3z M16 25h9a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-9a2 2 0 0 1 -2 -2v-10a2 2 0 0 1 2 -2z M34 25h9a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-9a2 2 0 0 1 -2 -2v-10a2 2 0 0 1 2 -2z M50 32a3 3 0 1 0 6 0a3 3 0 1 0 -6 0z M2 22h6v20h-6z M8 29h3v6h-3z"),
        ["point"] = G(4, 4, 56, 56, "M4 32a28 28 0 1 0 56 0a28 28 0 1 0 -56 0z M11 32a21 21 0 1 0 42 0a21 21 0 1 0 -42 0z M20 32a12 12 0 1 0 24 0a12 12 0 1 0 -24 0z"),
        ["ssd"] = G(10, 5, 44, 54, "M16 5h32a6 6 0 0 1 6 6v42a6 6 0 0 1 -6 6h-32a6 6 0 0 1 -6 -6v-42a6 6 0 0 1 6 -6z M20 12h24a3 3 0 0 1 3 3v16a3 3 0 0 1 -3 3h-24a3 3 0 0 1 -3 -3v-16a3 3 0 0 1 3 -3z M19 42h4v10h-4z M26 42h4v10h-4z M33 42h4v10h-4z M40 42h4v10h-4z"),
        ["unknown"] = G(3, 3, 58, 58, "M3 32a29 29 0 1 0 58 0a29 29 0 1 0 -58 0z M32 14c-7 0-12 4.500-12 10h6c0-3 2.500-5 6-5s6 2 6 5c0 6-9 6-9 15h6c0-6 9-7 9-15 0-5.500-5-10-12-10z M31.9 46a0.1 0.1 0 1 0 0.2 0a0.1 0.1 0 1 0 -0.2 0z M28.2 50a3.8 3.8 0 1 0 7.6 0a3.8 3.8 0 1 0 -7.6 0z"),
    };

    static Glyph G(double x, double y, double w, double h, string d)
    {
        // F0 = even-odd fill, as in the SVGs
        var g = Geometry.Parse("F0 " + d);
        g.Freeze();
        return new Glyph(new Rect(x, y, w, h), g);
    }

    // width / height of a glyph
    public static double Aspect(string glyph) => Get(glyph).ViewBox.Width / Get(glyph).ViewBox.Height;

    static Glyph Get(string glyph) => glyphs.TryGetValue(glyph, out var g) ? g : glyphs["unknown"];

    // Glyph in the base colour, the lower `fraction` (or the left part when !up) in the fill colour
    public static void DrawGlyph(DrawingContext dc, string glyph, Rect box, Brush baseBrush, Brush fillBrush, double fraction, bool up)
    {
        var g = Get(glyph);
        var vb = g.ViewBox;
        var t = new TransformGroup();
        t.Children.Add(new TranslateTransform(-vb.X, -vb.Y));
        t.Children.Add(new ScaleTransform(box.Width / vb.Width, box.Height / vb.Height));
        t.Children.Add(new TranslateTransform(box.X, box.Y));
        dc.PushTransform(t);
        dc.DrawGeometry(baseBrush, null, g.Path);
        dc.Pop();

        fraction = Math.Clamp(fraction, 0, 1);
        if (fraction <= 0) return;
        var clip = up
            ? new Rect(box.X, box.Bottom - box.Height * fraction, box.Width, box.Height * fraction)
            : new Rect(box.X, box.Y, box.Width * fraction, box.Height);
        dc.PushClip(new RectangleGeometry(clip));
        dc.PushTransform(t);
        dc.DrawGeometry(fillBrush, null, g.Path);
        dc.Pop();
        dc.Pop();
    }

    // ---- fire-1..5.svg (viewBox 0 0 24 24) ----
    const string Outer = "M12 2 C12 6 17 8 17 14 C17 18 14.8 21 12 21 C9.2 21 7 18 7 14 C7 11 8.5 9.5 9.5 8 C10 10 11 10.5 11.5 10 C12.5 8 12 5 12 2 Z";
    const string Inner = "M12 21 C10.3 21 9.2 19.6 9.2 17.8 C9.2 15.8 11 14.8 12 12.5 C13 14.8 14.8 15.8 14.8 17.8 C14.8 19.6 13.7 21 12 21 Z";

    static readonly Drawing[] fires =
    [
        Fire((Outer, "#4caf50", Scale(.55))),
        Fire((Outer, "#cddc39", Scale(.75)), (Inner, "#f9a825", Scale(.75))),
        Fire((Outer, "#ffc107", null), (Inner, "#fff59d", null)),
        Fire((Outer, "#ff7043", Shift(8, 4)), (Outer, "#ff7043", null), (Inner, "#ffc107", null)),
        Fire((Outer, "#b71c1c", Shift(-3, 5)), (Outer, "#b71c1c", Shift(9, 5)), (Outer, "#e53935", null), (Inner, "#ff9800", null)),
    ];

    // translate(12 21) scale(s) translate(-12 -21): shrink towards the bottom centre
    static Transform Scale(double s) => new ScaleTransform(s, s, 12, 21);

    // translate(x y) scale(.7): the small side flames
    static Transform Shift(double x, double y)
    {
        var t = new TransformGroup();
        t.Children.Add(new ScaleTransform(.7, .7));
        t.Children.Add(new TranslateTransform(x, y));
        return t;
    }

    static Drawing Fire(params (string d, string color, Transform? t)[] parts)
    {
        var group = new DrawingGroup();
        foreach (var (d, color, t) in parts)
        {
            var geo = Geometry.Parse(d).Clone();
            if (t != null) geo.Transform = t;
            group.Children.Add(new GeometryDrawing(new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)), null, geo));
        }
        // keep the 24x24 box even when the flames don't fill it
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
        group.Freeze();
        return group;
    }

    public static void DrawFire(DrawingContext dc, int level, Rect box)
    {
        var s = Math.Min(box.Width, box.Height);
        var r = new Rect(box.X + (box.Width - s) / 2, box.Y + (box.Height - s) / 2, s, s);
        dc.DrawDrawing(Resize(fires[Math.Clamp(level, 1, 5) - 1], r));
    }

    static Drawing Resize(Drawing d, Rect r)
    {
        var g = new DrawingGroup { Transform = new MatrixTransform(r.Width / 24, 0, 0, r.Height / 24, r.X, r.Y) };
        g.Children.Add(d);
        return g;
    }

    // ---- gauges ----

    // 270° arc open at the bottom, like CircleGauge.qml
    public static void DrawArc(DrawingContext dc, Point c, double r, double width, double fraction, Brush track, Brush fill)
    {
        DrawArcSpan(dc, c, r, width, 1, track);
        if (fraction > 0) DrawArcSpan(dc, c, r, width, Math.Min(1, fraction), fill);
    }

    static void DrawArcSpan(DrawingContext dc, Point c, double r, double width, double fraction, Brush brush)
    {
        const double start = Math.PI * 0.75, span = Math.PI * 1.5;
        var end = start + span * fraction;
        var p0 = new Point(c.X + r * Math.Cos(start), c.Y + r * Math.Sin(start));
        var p1 = new Point(c.X + r * Math.Cos(end), c.Y + r * Math.Sin(end));
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(p0, false, false);
            ctx.ArcTo(p1, new Size(r, r), 0, span * fraction > Math.PI, SweepDirection.Clockwise, true, false);
        }
        var pen = new Pen(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawGeometry(null, pen, geo);
    }

    // Rounded horizontal bar, like BarGauge.qml
    public static void DrawBar(DrawingContext dc, Rect r, double fraction, Brush track, Brush fill)
    {
        var rad = r.Height / 2;
        dc.DrawRoundedRectangle(track, null, r, rad, rad);
        fraction = Math.Clamp(fraction, 0, 1);
        if (fraction > 0)
            dc.DrawRoundedRectangle(fill, null, new Rect(r.X, r.Y, Math.Max(r.Height, r.Width * fraction), r.Height), rad, rad);
    }
}
