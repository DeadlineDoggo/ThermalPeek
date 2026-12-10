using System.Windows.Threading;
using LibreHardwareMonitor.Hardware;

namespace ThermalPeek.Core;

// One temperature sensor as LibreHardwareMonitor reports it
public sealed record SensorInfo(string Id, string Name, string HardwareName, HardwareType HardwareType, double Celsius)
{
    public string FullName => $"{HardwareName}: {Name}";
}

// Polls LibreHardwareMonitor on a worker thread and publishes snapshots on the UI thread.
// Keeps a short history of every temperature sensor for the graph.
public sealed class SensorService : IDisposable
{
    readonly Computer computer = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true,
        IsMotherboardEnabled = true,
        IsStorageEnabled = true,
        IsControllerEnabled = true,
        IsMemoryEnabled = true,     // DDR5 modules report a temperature
        IsPsuEnabled = true,
        IsBatteryEnabled = true,
    };
    readonly Dispatcher ui;
    readonly Lock gate = new();
    readonly Dictionary<string, List<double>> history = [];
    Timer? timer;
    bool opened, disposed;
    int maxPoints = 150;

    public IReadOnlyDictionary<string, SensorInfo> Current { get; private set; } = new Dictionary<string, SensorInfo>();
    public bool Ready { get; private set; }

    // Raised on the UI thread after every poll
    public event Action? Updated;

    public SensorService(Dispatcher ui) => this.ui = ui;

    // Starts polling, or changes the rate / history length later
    public void Configure(int rateSeconds, int graphMinutes)
    {
        rateSeconds = Math.Max(1, rateSeconds);
        maxPoints = Math.Max(10, (int)Math.Round(graphMinutes * 60.0 / rateSeconds));
        timer ??= new Timer(_ => Poll());
        timer.Change(TimeSpan.Zero, TimeSpan.FromSeconds(rateSeconds));
    }

    public double Celsius(string id) => Current.TryGetValue(id, out var s) ? s.Celsius : double.NaN;

    // Copy of the history of one sensor, oldest first (NaN = no value at that time)
    public double[] History(string id)
    {
        lock (gate) return history.TryGetValue(id, out var h) ? [.. h] : [];
    }

    public int MaxPoints => maxPoints;

    void Poll()
    {
        // Timer callbacks may overlap when the hardware is slow; skip instead of queueing
        if (!gate.TryEnter()) return;
        try
        {
            if (disposed) return;
            if (!opened) { computer.Open(); opened = true; }
            var found = new Dictionary<string, SensorInfo>();
            foreach (var hw in computer.Hardware) Collect(hw, found);

            foreach (var id in history.Keys.Union(found.Keys).ToList())
            {
                if (!history.TryGetValue(id, out var h)) history[id] = h = [];
                h.Add(found.TryGetValue(id, out var s) ? s.Celsius : double.NaN);
                if (h.Count > maxPoints) h.RemoveRange(0, h.Count - maxPoints);
            }

            ui.BeginInvoke(() =>
            {
                Current = found;
                Ready = true;
                Updated?.Invoke();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("ThermalPeek poll failed: " + ex);
        }
        finally
        {
            gate.Exit();
        }
    }

    static void Collect(IHardware hw, Dictionary<string, SensorInfo> into)
    {
        hw.Update();
        foreach (var sub in hw.SubHardware) Collect(sub, into);
        foreach (var s in hw.Sensors)
        {
            if (s.SensorType != SensorType.Temperature) continue;
            // Unplugged / sleeping sensors report null or nonsense
            if (s.Value is not { } v || float.IsNaN(v) || v <= -100 || v >= 250) continue;
            into[s.Identifier.ToString()] = new SensorInfo(s.Identifier.ToString(), s.Name, hw.Name, hw.HardwareType, v);
        }
    }

    public void Dispose()
    {
        timer?.Dispose();
        lock (gate)
        {
            disposed = true;
            if (opened) computer.Close();
        }
    }
}
