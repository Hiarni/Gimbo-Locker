using System.Text.Json;
using System.Text.RegularExpressions;

namespace GimboLocker;

public sealed class WindowPlace
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool Maximized { get; set; }
}

/// <summary>Saved as a number: Dark first, so settings from before stay dark.</summary>
public enum ThemeChoice { Dark, System, Light, Warm }

/// <summary>settings.json; the first five names are older than the WPF interface and must stay.</summary>
public sealed class AppSettings : Observable
{
    bool autoClose, autoLockOnStart, closeToTray, startMinimized, iconsOnly, trayHintShown;
    bool notifications = true, checkUpdates = true;
    int autoCloseSeconds = 5;
    UiLanguage language;
    ThemeChoice theme;

    public bool AutoClose { get => autoClose; set => Set(ref autoClose, value); }
    public bool AutoLockOnStart { get => autoLockOnStart; set => Set(ref autoLockOnStart, value); }
    public int AutoCloseSeconds { get => autoCloseSeconds; set => Set(ref autoCloseSeconds, Math.Clamp(value, 1, 300)); }
    public bool CloseToTray { get => closeToTray; set => Set(ref closeToTray, value); }
    public bool StartMinimized { get => startMinimized; set => Set(ref startMinimized, value); }
    public bool Notifications { get => notifications; set => Set(ref notifications, value); }
    public bool CheckUpdates { get => checkUpdates; set => Set(ref checkUpdates, value); }
    public UiLanguage Language { get => language; set => Set(ref language, value); }
    public ThemeChoice Theme { get => theme; set => Set(ref theme, value); }
    /// <summary>Sidebar without labels, narrower.</summary>
    public bool IconsOnly { get => iconsOnly; set => Set(ref iconsOnly, value); }
    /// <summary>"Läuft im Infobereich weiter" is shown once.</summary>
    public bool TrayHintShown { get => trayHintShown; set => Set(ref trayHintShown, value); }
    public WindowPlace? Window { get; set; }
}

/// <summary>Reads and writes %APPDATA%\GimboLocker; without a folder (demo, self-test) nothing is saved. Every access to it goes through <see cref="UserRights"/>.</summary>
public sealed partial class Store(string? folder)
{
    public static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GimboLocker");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string? Folder => folder;

    public AppSettings LoadSettings() => Load<AppSettings>("settings.json") ?? new();
    public void SaveSettings(AppSettings settings) => Save("settings.json", settings);

    public List<string> LoadDrives() => [.. (Load<List<string>>("volumes.json") ?? []).Select(NormalizeDrive).Where(x => x != "").Distinct()];
    public void SaveDrives(IEnumerable<string> drives) => Save("volumes.json", drives.ToList());

    /// <summary>"d", "D:" → "D:", anything else → "". Drive letters go into commands, so nothing else may pass.</summary>
    public static string NormalizeDrive(string? value)
    {
        var m = DriveRx().Match(value?.Trim() ?? "");
        return m.Success ? m.Groups[1].Value.ToUpperInvariant() + ":" : "";
    }

    [GeneratedRegex(@"^([A-Za-z]):?$")]
    private static partial Regex DriveRx();

    readonly HashSet<string> unread = [];   // exist but could not be read: kept as a copy before they are replaced

    T? Load<T>(string name) where T : class
    {
        if (folder is null) return null;
        var file = Path.Combine(folder, name);
        for (int attempt = 1; ; attempt++)
            try { return JsonSerializer.Deserialize<T>(UserRights.Run(folder, () => File.ReadAllText(file))); }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return null; }   // not saved yet; "no access" is something else
            catch (IOException) when (attempt < 5) { Thread.Sleep(100); }   // a backup or virus scanner holds it for a moment
            catch { unread.Add(name); throw; }
    }

    // written beside the target first: a crash while saving must not leave an empty list
    void Save<T>(string name, T value)
    {
        if (folder is null) return;
        var json = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        var file = Path.Combine(folder, name);
        UserRights.Run(folder, () =>
        {
            Directory.CreateDirectory(folder);
            if (unread.Contains(name))
            {
                if (File.Exists(file)) File.Copy(file, file + ".bad", true);
                unread.Remove(name);
            }
            using (var stream = File.Create(file + ".tmp"))
            {
                stream.Write(json);
                stream.Flush(true);   // on the disk before the old file goes
            }
            File.Move(file + ".tmp", file, true);
        });
    }
}
