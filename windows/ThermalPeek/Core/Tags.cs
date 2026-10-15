using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;

namespace ThermalPeek.Core;

// Port of contents/ui/Tags.js, adapted to LibreHardwareMonitor ids such as
// /amdcpu/0/temperature/2, /gpu-nvidia/0/temperature/0, /nvme/0/temperature/0, /lpc/nct6798d/0/temperature/1
public static partial class Tags
{
    public static readonly string[] Glyphs = ["cpu", "gpu", "nvme", "hdd", "ssd", "motherboard", "bolt", "unknown", "point"];

    // Suggest a short tag: CPU, C1.., GPU, NVME1.., SSD1.., else first word of the sensor name
    public static string AutoTag(SensorInfo s)
    {
        Match m;
        switch (s.HardwareType)
        {
            case HardwareType.Cpu:
                if ((m = CoreNumber().Match(s.Name)).Success) return "C" + m.Groups[1].Value;
                return "CPU";
            case HardwareType.GpuNvidia:
            case HardwareType.GpuAmd:
            case HardwareType.GpuIntel:
                return "GPU";
            case HardwareType.Storage:
                var idx = Index(s.Id) + 1;
                return (IsNvme(s) ? "NVME" : Regex.IsMatch(s.HardwareName, "ssd", RegexOptions.IgnoreCase) ? "SSD" : "HDD") + idx;
            case HardwareType.Memory:
                return "RAM";
            case HardwareType.Motherboard:
            case HardwareType.SuperIO:
                return "MB";
        }
        var word = s.Name.Split([' ', ':', '#'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        return word.ToUpperInvariant()[..Math.Min(6, word.Length)];
    }

    // Guess the glyph for a sensor
    public static string AutoIcon(SensorInfo s) => s.HardwareType switch
    {
        HardwareType.Cpu => "cpu",
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => "gpu",
        HardwareType.Storage => IsNvme(s) ? "nvme" : Regex.IsMatch(s.HardwareName, "ssd", RegexOptions.IgnoreCase) ? "ssd" : "hdd",
        HardwareType.Motherboard or HardwareType.SuperIO => "motherboard",
        HardwareType.Psu or HardwareType.Battery => "bolt",
        _ => "unknown",
    };

    // Fallbacks when the sensor is not present right now: guess from the saved id
    public static string AutoTag(string id, string name) =>
        id.Contains("cpu") ? "CPU" : id.Contains("gpu") ? "GPU" : id.StartsWith("/nvme") ? "NVME" : (name.Split(' ').FirstOrDefault() ?? "").ToUpperInvariant();

    public static string AutoIcon(string id) =>
        id.Contains("cpu") ? "cpu" : id.Contains("gpu") ? "gpu" : id.StartsWith("/nvme") ? "nvme" : id.StartsWith("/hdd") ? "hdd" : "unknown";

    static bool IsNvme(SensorInfo s) => s.Id.StartsWith("/nvme") || Regex.IsMatch(s.HardwareName, "nvme", RegexOptions.IgnoreCase);

    // "/nvme/1/temperature/0" -> 1
    static int Index(string id)
    {
        var parts = id.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 && int.TryParse(parts[1], out var n) ? n : 0;
    }

    [GeneratedRegex(@"Core #?(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex CoreNumber();
}
