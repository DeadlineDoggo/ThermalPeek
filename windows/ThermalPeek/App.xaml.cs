using System.IO;
using System.Windows;
using System.Windows.Threading;
using LibreHardwareMonitor.Hardware;
using ThermalPeek.Core;
using ThermalPeek.Tray;
using ThermalPeek.Views;

namespace ThermalPeek;

public partial class App : Application
{
    const string MutexName = @"Local\ThermalPeek.SingleInstance";
    const string ShowEventName = @"Local\ThermalPeek.ShowSettings";

    Mutex? mutex;
    EventWaitHandle? showEvent;
    SensorService? sensors;
    TrayController? tray;
    BarWindow? bar;
    DesktopWindow? desktop;
    SettingsWindow? settingsWindow;
    readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly TempLogger logger = new();
    bool firstRun;

    public Settings Settings { get; private set; } = new();
    public SensorService Sensors => sensors!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args.Select(a => a.ToLowerInvariant()).ToHashSet();

        // Already running: ask that instance to open its settings and quit
        mutex = new Mutex(true, MutexName, out var isNew);
        if (!isNew && !(args.Contains("--elevated") && Acquire(mutex, TimeSpan.FromSeconds(5))))
        {
            try { EventWaitHandle.OpenExisting(ShowEventName).Set(); } catch (WaitHandleCannotBeOpenedException) { }
            Shutdown();
            return;
        }

        // CPU, drive and board sensors need administrator rights (kernel driver / SMART);
        // without them only some GPU sensors work. Cancelled UAC prompt = keep going limited.
        if (!SystemIntegration.IsAdmin && !args.Contains("--no-elevate") && !args.Contains("--elevated"))
        {
            mutex.ReleaseMutex();
            if (SystemIntegration.RelaunchAsAdmin())
            {
                mutex.Dispose();
                mutex = null;
                Shutdown();
                return;
            }
            Acquire(mutex, Timeout.InfiniteTimeSpan);
        }

        showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        ThreadPool.RegisterWaitForSingleObject(showEvent, (_, _) => Dispatcher.BeginInvoke(ShowSettings), null, -1, false);

        firstRun = !File.Exists(Settings.Store.FilePath);
        Settings = Settings.Store.Load();
        saveTimer.Tick += (_, _) => { saveTimer.Stop(); Save(); };

        sensors = new SensorService(Dispatcher);
        sensors.Updated += OnSensorsUpdated;
        tray = new TrayController(this);
        ApplyAll();
    }

    // A crashed instance leaves the mutex abandoned; we own it then anyway
    static bool Acquire(Mutex m, TimeSpan timeout)
    {
        try { return m.WaitOne(timeout); }
        catch (AbandonedMutexException) { return true; }
    }

    void OnSensorsUpdated()
    {
        logger.Check(Settings, Sensors.Current);
        if (firstRun)
        {
            firstRun = false;
            Settings.Sensors = DefaultSelection(Sensors.Current.Values);
            Save();
            ApplyAll();
            ShowSettings();
            return;
        }
        Refresh();
    }

    void Refresh()
    {
        tray?.Refresh(Settings, Sensors);
        bar?.Refresh(Settings, Sensors);
        desktop?.Refresh(Settings, Sensors);
        settingsWindow?.RefreshValues();
    }

    // Re-read every setting: rate, windows, icons
    void ApplyAll()
    {
        Sensors.Configure(Settings.UpdateRate, Settings.GraphMinutes);

        if (Settings.ShowBar) { bar ??= new BarWindow(this); bar.Refresh(Settings, Sensors); bar.Show(); }
        else { bar?.Close(); bar = null; }

        if (Settings.ShowDesktop) { desktop ??= new DesktopWindow(this); desktop.Refresh(Settings, Sensors); desktop.Show(); }
        else { desktop?.Close(); desktop = null; }

        Refresh();
    }

    // From the settings window
    public void Apply(Settings s)
    {
        Settings = s;
        Save();
        ApplyAll();
    }

    // Small change from a menu or window move. apply = also redraw windows / icons.
    public void Edit(Action<Settings> change, bool apply)
    {
        change(Settings);
        saveTimer.Stop();
        saveTimer.Start();
        if (apply) ApplyAll();
    }

    public void Toggle(Action<Settings> change) => Edit(change, apply: true);

    void Save()
    {
        try { Settings.Store.Save(Settings); }
        catch (IOException ex) { System.Diagnostics.Debug.WriteLine("ThermalPeek save failed: " + ex.Message); }
    }

    public void ShowSettings()
    {
        if (settingsWindow == null)
        {
            settingsWindow = new SettingsWindow(this);
            settingsWindow.Closed += (_, _) => settingsWindow = null;
            settingsWindow.Show();
        }
        if (settingsWindow.WindowState == WindowState.Minimized) settingsWindow.WindowState = WindowState.Normal;
        // Windows refuses to activate a window of a background app: briefly topmost brings it up anyway
        settingsWindow.Topmost = true;
        settingsWindow.Activate();
        settingsWindow.Topmost = false;
    }

    public void Quit()
    {
        saveTimer.Stop();
        Save();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        tray?.Dispose();
        sensors?.Dispose();
        showEvent?.Dispose();
        try { mutex?.ReleaseMutex(); } catch (ApplicationException) { }
        mutex?.Dispose();
        base.OnExit(e);
    }

    // First start: one sensible sensor per CPU, GPU and drive
    static List<SensorEntry> DefaultSelection(IEnumerable<SensorInfo> all)
    {
        string[] cpuPrefs = ["Core (Tctl/Tdie)", "Tctl/Tdie", "CPU Package", "Package", "Core Max", "Core Average"];
        string[] gpuPrefs = ["GPU Core", "GPU Hot Spot"];
        string[] diskPrefs = ["Composite Temperature", "Temperature", "Temperature 1"];

        SensorInfo? Pick(IEnumerable<SensorInfo> group, string[] prefs) =>
            prefs.Select(p => group.FirstOrDefault(s => s.Name.Equals(p, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(s => s != null)
            ?? group.FirstOrDefault();

        var picked = new List<SensorInfo>();
        foreach (var hw in all.GroupBy(s => (s.HardwareType, s.HardwareName, Hw: string.Join("/", s.Id.Split('/', StringSplitOptions.RemoveEmptyEntries).Take(2)))))
        {
            var p = hw.Key.HardwareType switch
            {
                HardwareType.Cpu => Pick(hw, cpuPrefs),
                HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => Pick(hw, gpuPrefs),
                HardwareType.Storage => Pick(hw, diskPrefs),
                _ => null,
            };
            if (p != null) picked.Add(p);
        }
        return [.. picked
            .OrderBy(s => s.HardwareType switch { HardwareType.Cpu => 0, HardwareType.Storage => 2, _ => 1 })
            .Select(s => new SensorEntry { SensorId = s.Id, Name = s.FullName })];
    }
}
