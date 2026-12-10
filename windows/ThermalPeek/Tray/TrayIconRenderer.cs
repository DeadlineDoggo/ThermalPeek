using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ThermalPeek.Core;
using ThermalPeek.Rendering;
using Drawing = System.Drawing;

namespace ThermalPeek.Tray;

// Draws one sensor into a notification-area icon. The tray is tiny (16 px at 100 %), so every mode
// is a compact variant of its gauge; the tag and full name live in the tooltip.
public static partial class TrayIconRenderer
{
    // Small-icon size for the primary monitor's DPI (16, 20, 24, 32 …)
    public static int IconSize
    {
        get
        {
            var dpi = GetDpiForSystem();
            var s = GetSystemMetricsForDpi(49 /* SM_CXSMICON */, dpi);
            return s > 0 ? s : 16;
        }
    }

    public static Drawing.Icon Render(Settings cfg, Reading r, string glyph) => RenderAt(IconSize, cfg, r, glyph);

    public static Drawing.Icon RenderAt(int size, Settings cfg, Reading r, string glyph) =>
        Render(size, dc => Draw(dc, size, cfg, r, glyph));

    // The sensor tag (CPU, GPU …) as an icon of its own, placed next to the value icon
    public static Drawing.Icon RenderTag(Settings cfg, string tag)
    {
        var n = IconSize;
        return Render(n, dc =>
        {
            if (cfg.TrayBackground)
                dc.DrawRoundedRectangle(Look.Brush(Color.FromRgb(0x20, 0x20, 0x20), 0.9), null, new Rect(0, 0, n, n), n * 0.18, n * 0.18);
            DrawTagText(dc, tag, TextColor(cfg), n);
        });
    }

    // Full-height letters; long tags are squeezed horizontally (down to 55 %) before the font shrinks
    static void DrawTagText(DrawingContext dc, string s, Color color, int n)
    {
        double size = n * 1.15;
        FormattedText t;
        double sx;
        while (true)
        {
            t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Look.Bold, size,
                Look.Brush(color), null, TextFormattingMode.Display, 1.0);
            sx = Math.Min(1.0, n / Math.Max(1, t.Width));
            if ((sx >= 0.55 && t.Extent <= n + 1) || size <= 6) break;
            size -= 0.5;
        }
        sx = Math.Min(1.0, n / Math.Max(1, t.Width));
        var inkTop = t.Height + t.OverhangAfter - t.Extent;
        var y = (n - t.Extent) / 2 - inkTop;
        var w = t.Width * sx;
        dc.PushTransform(new ScaleTransform(sx, 1.0, 0, 0));
        dc.DrawText(t, new Point(Math.Round((n - w) / 2) / sx, Math.Round(y)));
        dc.Pop();
    }

    static Color TextColor(Settings cfg) => cfg.UseCustomTextColor ? Look.Parse(cfg.TextColor, Colors.White)
        : SystemIntegration.TaskbarLight && !cfg.TrayBackground ? Color.FromRgb(0x1b, 0x1b, 0x1b) : Colors.White;

    // The app's own icon (shown when no sensor icon is visible)
    public static Drawing.Icon AppIcon() => Render(IconSize, dc => Shapes.DrawFire(dc, 4, new Rect(0, 0, IconSize, IconSize)));

    static void Draw(DrawingContext dc, int n, Settings cfg, Reading r, string glyph)
    {
        var fg = TextColor(cfg);
        var level = Look.Brush(r.LevelColor);
        var track = Look.Brush(fg, 0.25);
        var full = new Rect(0, 0, n, n);

        if (cfg.TrayBackground)
            dc.DrawRoundedRectangle(Look.Brush(Color.FromRgb(0x20, 0x20, 0x20), 0.9), null, full, n * 0.18, n * 0.18);

        var box = full;

        switch (cfg.TrayMode)
        {
            case "circle":
            {
                var d = Math.Min(box.Width, box.Height);
                var o = new Point(box.X + box.Width / 2, box.Y + box.Height / 2);
                var lw = Math.Max(1.5, d * 0.11);
                Shapes.DrawArc(dc, o, d / 2.0 - lw / 2, lw, r.Fraction, track, level);
                var inner = d - 1.4 * lw;
                DrawFitted(dc, r.Number, fg, new Rect(o.X - inner / 2, o.Y - inner / 2, inner, inner), 0.7);
                break;
            }
            case "bar":
            {
                var bh = Math.Max(2, Math.Round(box.Height * 0.16));
                DrawFitted(dc, r.Number, fg, new Rect(box.X, box.Y, box.Width, box.Height - bh - 1), 0.95);
                Shapes.DrawBar(dc, new Rect(box.X + 0.5, box.Bottom - bh, box.Width - 1, bh), r.Fraction, track, level);
                break;
            }
            case "fire":
                Shapes.DrawFire(dc, r.Level, box);
                break;
            case "icon":
            {
                var a = Shapes.Aspect(glyph);
                double w = a >= 1 ? box.Width : box.Height * a, h = a >= 1 ? box.Width / a : box.Height;
                if (h > box.Height) { w *= box.Height / h; h = box.Height; }
                var gb = new Rect(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
                Shapes.DrawGlyph(dc, glyph, gb, Look.Brush(Look.Parse(cfg.IconColor, Colors.Gray)), Look.Brush(r.FillColor), r.Fraction, cfg.TrayFillDirection != "side");
                break;
            }
            default: // text: just the number in the level colour
                DrawFitted(dc, r.Number, r.LevelColor, box, 1.0);
                break;
        }
    }

    // Number as large as fits into the box (2 digits fill the icon, 3 digits shrink)
    static void DrawFitted(DrawingContext dc, string s, Color color, Rect box, double heightShare)
    {
        double size = box.Height * heightShare * 1.15;
        FormattedText t;
        while (true)
        {
            t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Look.Bold, size,
                Look.Brush(color), null, TextFormattingMode.Display, 1.0);
            if ((t.Width <= box.Width + 0.5 && t.Extent <= box.Height + 1) || size <= 6) break;
            size -= 0.5;
        }
        // centre on the ink, not on the line box (digits have no descenders)
        var inkTop = t.Height + t.OverhangAfter - t.Extent;
        var y = box.Y + (box.Height - t.Extent) / 2 - inkTop;
        dc.DrawText(t, new Point(Math.Round(box.X + (box.Width - t.Width) / 2), Math.Round(y)));
    }

    static Drawing.Icon Render(int n, Action<DrawingContext> paint)
    {
        var dv = new DrawingVisual();
        TextOptions.SetTextRenderingMode(dv, TextRenderingMode.Grayscale);
        RenderOptions.SetEdgeMode(dv, EdgeMode.Unspecified);
        using (var dc = dv.RenderOpen()) paint(dc);

        var rtb = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        var px = new byte[n * n * 4];
        rtb.CopyPixels(px, n * 4, 0);

        // premultiplied BGRA -> straight ARGB for GDI+
        for (int i = 0; i < px.Length; i += 4)
        {
            var a = px[i + 3];
            if (a is 0 or 255) continue;
            px[i] = (byte)Math.Min(255, px[i] * 255 / a);
            px[i + 1] = (byte)Math.Min(255, px[i + 1] * 255 / a);
            px[i + 2] = (byte)Math.Min(255, px[i + 2] * 255 / a);
        }

        using var bmp = new Drawing.Bitmap(n, n, Drawing.Imaging.PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Drawing.Rectangle(0, 0, n, n), Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat);
        Marshal.Copy(px, 0, data.Scan0, px.Length);
        bmp.UnlockBits(data);

        var h = bmp.GetHicon();
        try { return (Drawing.Icon)Drawing.Icon.FromHandle(h).Clone(); }
        finally { DestroyIcon(h); }
    }

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForSystem();

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetricsForDpi(int index, uint dpi);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr handle);
}
