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

    // The app's own icon (shown when no sensor icon is visible)
    public static Drawing.Icon AppIcon() => Render(IconSize, dc => Shapes.DrawFire(dc, 4, new Rect(0, 0, IconSize, IconSize)));

    static void Draw(DrawingContext dc, int n, Settings cfg, Reading r, string glyph)
    {
        var fg = cfg.UseCustomTextColor ? Look.Parse(cfg.TextColor, Colors.White)
            : SystemIntegration.TaskbarLight && !cfg.TrayBackground ? Color.FromRgb(0x1b, 0x1b, 0x1b) : Colors.White;
        var level = Look.Brush(r.LevelColor);
        var track = Look.Brush(fg, 0.25);
        var box = new Rect(0, 0, n, n);

        if (cfg.TrayBackground)
            dc.DrawRoundedRectangle(Look.Brush(Color.FromRgb(0x20, 0x20, 0x20), 0.9), null, box, n * 0.18, n * 0.18);

        switch (cfg.TrayMode)
        {
            case "circle":
            {
                var lw = Math.Max(1.5, n * 0.11);
                Shapes.DrawArc(dc, new Point(n / 2.0, n / 2.0), n / 2.0 - lw / 2, lw, r.Fraction, track, level);
                DrawFitted(dc, r.Number, fg, new Rect(lw * 0.7, lw * 0.7, n - 1.4 * lw, n - 1.4 * lw), 0.7);
                break;
            }
            case "bar":
            {
                var bh = Math.Max(2, Math.Round(n * 0.16));
                DrawFitted(dc, r.Number, fg, new Rect(0, 0, n, n - bh - 1), 0.95);
                Shapes.DrawBar(dc, new Rect(0.5, n - bh, n - 1, bh), r.Fraction, track, level);
                break;
            }
            case "fire":
                Shapes.DrawFire(dc, r.Level, box);
                break;
            case "icon":
            {
                var a = Shapes.Aspect(glyph);
                double w = a >= 1 ? n : n * a, h = a >= 1 ? n / a : n;
                var gb = new Rect((n - w) / 2, (n - h) / 2, w, h);
                Shapes.DrawGlyph(dc, glyph, gb, Look.Brush(Look.Parse(cfg.IconColor, Colors.Gray)), Look.Brush(r.FillColor), r.Fraction, cfg.FillDirection != "side");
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
