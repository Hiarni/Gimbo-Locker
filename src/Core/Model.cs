using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace GimboLocker;

public enum Tone { Neutral, Ok, Warn, Error }

/// <summary>What the model asks of the windows; the self-test answers instead.</summary>
public interface IShell
{
    /// <summary>The main window is visible: messages appear there, otherwise as a notification.</summary>
    bool WindowShown { get; }
    bool Confirm(string title, string text, string yes, Tone tone = Tone.Neutral);
    void Info(string title, string text);
    /// <summary>null = cancelled.</summary>
    string? AskPassword(string drive, int number, int count, string? error);
    void Toast(string title, string text, Tone tone, string? action = null, Action? click = null);
    void Open(string page, string? tab = null);
    /// <summary>Like the X of the window: hides or exits, depending on the setting.</summary>
    void CloseWindow();
    /// <summary>Exits; <paramref name="next"/> starts what follows (setup, new version) after the instance lock is free.</summary>
    void Quit(Action next);
}

public sealed class Command(Func<object?, Task> run) : ICommand
{
    public Command(Func<Task> run) : this(_ => run()) { }
    public Command(Action run) : this(_ => { run(); return Task.CompletedTask; }) { }
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter) => true;
    public async void Execute(object? parameter) => await run(parameter);
}

public sealed record LogLine(string Time, string Text, Tone Tone);
public sealed record DriveChoice(string Letter, string Text);
public sealed record Delay(int Seconds)
{
    public string Text => Seconds switch { 1 => L.T("1 Sekunde", "1 second"), 60 => L.T("1 Minute", "1 minute"), > 60 when Seconds % 60 == 0 => L.T($"{Seconds / 60} Minuten", $"{Seconds / 60} minutes"), _ => L.T($"{Seconds} Sekunden", $"{Seconds} seconds") };
}

public sealed class DriveItem(string letter) : Observable
{
    LockState state;
    Volume? volume;
    bool present = true;

    public string Letter => letter;
    public LockState State { get => state; set { if (Set(ref state, value)) Raise(null); } }
    public bool Locked => state == LockState.Locked;
    public bool Known => state != LockState.Checking;
    /// <summary>Not plugged in: there is nothing to lock.</summary>
    public bool Missing => !present && state == LockState.Unknown;
    public Tone Tone => state switch { LockState.Locked => Tone.Ok, LockState.Unlocked => Tone.Warn, LockState.Unknown => Tone.Error, _ => Tone.Neutral };
    public string StateText => state switch { LockState.Locked => L.T("Gesperrt", "Locked"), LockState.Unlocked => L.T("Entsperrt", "Unlocked"), LockState.Unknown => L.T("Unbekannt", "Unknown"), _ => L.T("Prüfe …", "Checking …") };
    public string Detail => Locked ? L.T("BitLocker-Laufwerk", "BitLocker drive") : volume is not null ? $"{volume.Label} · {volume.Space}" : present ? L.T("BitLocker-Laufwerk", "BitLocker drive") : L.T("Nicht angeschlossen", "Not connected");
    public string Action => Locked ? L.T("Entsperren", "Unlock") : L.T("Sperren", "Lock");
    /// <summary>Screen readers: the letter stands in a text of its own.</summary>
    public string ActionName => $"{letter} {Action}";
    public string RemoveName => L.T($"{letter} aus der Verwaltung entfernen", $"Remove {letter} from the list");
    public SymbolRegular Icon => Locked ? SymbolRegular.LockClosed24 : SymbolRegular.LockOpen24;
    public SymbolRegular ActionIcon => Locked ? SymbolRegular.LockOpen24 : SymbolRegular.LockClosed24;

    public void Refresh() => Raise(null);

    public void SetVolume(bool isPresent, Volume? value)
    {
        present = isPresent;
        volume = value;
        Raise(nameof(Detail));
    }
}

/// <summary>State and actions behind window, tray card, tray menu and notifications.</summary>
public sealed class Model : Observable
{
    readonly IDrives drives;
    readonly IShell shell;
    readonly Store store;
    readonly Autostart autostart;
    readonly string exe;
    readonly bool unreadable;   // settings or drive list
    HashSet<string> lockedLetters = [];   // locked BitLocker drives: Windows reports them as not ready

    public Model(IDrives drives, IShell shell, Store store, string exe)
    {
        (this.drives, this.shell, this.store, this.exe) = (drives, shell, store, exe);
        autostart = new Autostart(exe);
        try { Settings = store.LoadSettings(); }
        catch (Exception ex) { Settings = new(); unreadable = true; Log(L.T("Einstellungen konnten nicht gelesen werden: ", "Settings could not be read: ") + ex.Message, Tone.Error); }
        try { foreach (var d in store.LoadDrives()) Drives.Add(new DriveItem(d)); }
        catch (Exception ex) { unreadable = true; Log(L.T("Laufwerksliste konnte nicht gelesen werden: ", "Drive list could not be read: ") + ex.Message, Tone.Error); }
        Settings.PropertyChanged += (_, _) => SaveSettings();
        Delays = [.. new[] { 3, 5, 10, 15, 30, 60, 120, 300 }.Append(Settings.AutoCloseSeconds).Distinct().Order().Select(s => new Delay(s))];
    }

    public AppSettings Settings { get; }
    public ObservableCollection<DriveItem> Drives { get; } = [];
    public ObservableCollection<DriveChoice> Available { get; } = [];
    public IReadOnlyList<Delay> Delays { get; private set; }
    public static string VersionText { get; } = (AppUpdate.ParseVersion(typeof(Model).Assembly.GetName().Version?.ToString()) ?? new(0, 0, 0)).ToString(3);

    // ---- commands

    public ICommand LockAllCommand => new Command(() => LockAll());
    public ICommand UnlockAllCommand => new Command(UnlockAll);
    public ICommand ToggleCommand => new Command(p => p is not DriveItem d ? Task.CompletedTask : d.Locked ? Unlock(d) : LockOne(d));
    public ICommand RemoveCommand => new Command(p => p is DriveItem d ? Remove(d) : Task.CompletedTask);
    public ICommand AddCommand => new Command(Add);
    public ICommand RefreshCommand => new Command(Refresh);
    public ICommand CancelCommand => new Command(Cancel);
    public ICommand SearchUpdateCommand => new Command(() => CheckForUpdate(true));
    public ICommand InstallUpdateCommand => new Command(InstallUpdate);
    public ICommand ClearLogCommand => new Command(() => { LogLines.Clear(); Raise(nameof(Recent)); });
    public ICommand OpenLogCommand => new Command(() => Page = "log");
    public ICommand SidebarCommand => new Command(() => Settings.IconsOnly = !Settings.IconsOnly);

    // ---- pages and messages

    string page = "home", tab = "general", notice = "";
    Tone noticeTone;

    public string Page { get => page; set => Set(ref page, value); }
    public string Tab { get => tab; set => Set(ref tab, value); }
    public string Notice { get => notice; set => Set(ref notice, value); }
    public Tone NoticeTone { get => noticeTone; private set => Set(ref noticeTone, value); }

    /// <summary>In the window as a line at the bottom, otherwise as a notification.</summary>
    void Tell(string title, string text, Tone tone, string? action = null, Action? click = null)
    {
        if (shell.WindowShown)
        {
            NoticeTone = tone;
            Notice = "";   // the same text again must show again
            Notice = text == "" ? title : $"{title}. {text}";
        }
        else if (Settings.Notifications) shell.Toast(title, text, tone, action, click);
    }

    const int LogLimit = 300;
    public ObservableCollection<LogLine> LogLines { get; } = [];
    public IReadOnlyList<LogLine> Recent => [.. LogLines.Take(4)];

    public void Log(string text, Tone tone = Tone.Neutral)
    {
        LogLines.Insert(0, new LogLine(DateTime.Now.ToString("HH:mm:ss"), text, tone));
        if (LogLines.Count > LogLimit) LogLines.RemoveAt(LogLimit);
        Raise(nameof(Recent));
    }

    public void SaveSettings()
    {
        try { store.SaveSettings(Settings); }
        catch (Exception ex) { Log(L.T("Einstellungen konnten nicht gespeichert werden: ", "Settings could not be saved: ") + ex.Message, Tone.Error); }
    }

    void SaveDrives()
    {
        try { store.SaveDrives(Drives.Select(d => d.Letter)); }
        catch (Exception ex) { Log(L.T("Laufwerksliste konnte nicht gespeichert werden: ", "Drive list could not be saved: ") + ex.Message, Tone.Error); }
    }

    // ---- overview

    DateTime? checkedAt;

    public int LockedCount => Drives.Count(d => d.Locked);
    int OpenCount => Drives.Count(d => d.State == LockState.Unlocked);
    bool Checking => Drives.Any(d => !d.Known);
    public bool Empty => Drives.Count == 0;
    public bool AllLocked => !Empty && LockedCount == Drives.Count;
    public double Fraction => Empty ? 0 : (double)LockedCount / Drives.Count;
    public string Ring => Empty ? "–" : $"{LockedCount} / {Drives.Count}";
    public string Chip => Empty ? "0" : L.T($"{LockedCount} von {Drives.Count}", $"{LockedCount} of {Drives.Count}");
    public Tone Overall => Empty || Checking ? Tone.Neutral : AllLocked ? Tone.Ok : OpenCount > 0 ? Tone.Warn : Tone.Error;
    /// <summary>Short: under the ring, in the tray card.</summary>
    public string Short => Empty ? L.T("keine Laufwerke", "no drives") : Checking ? L.T("prüfe …", "checking …") : AllLocked ? L.T("alles zu", "all locked") : OpenCount > 0 ? L.T($"{OpenCount} offen", $"{OpenCount} open") : L.T($"{Drives.Count - LockedCount} unbekannt", $"{Drives.Count - LockedCount} unknown");

    public string Title
    {
        get
        {
            if (Empty) return L.T("Noch kein Laufwerk hinzugefügt", "No drive added yet");
            if (Checking) return L.T("Status wird geprüft", "Checking the status");
            if (AllLocked) return Drives.Count == 1 ? L.T($"Laufwerk {Drives[0].Letter} ist gesperrt", $"Drive {Drives[0].Letter} is locked") : L.T("Alle Laufwerke sind gesperrt", "All drives are locked");
            if (OpenCount == 1) return L.T($"Laufwerk {Drives.First(d => d.State == LockState.Unlocked).Letter} ist noch offen", $"Drive {Drives.First(d => d.State == LockState.Unlocked).Letter} is still open");
            if (OpenCount > 1) return L.T($"{OpenCount} Laufwerke sind noch offen", $"{OpenCount} drives are still open");
            return L.T("Status nicht für alle Laufwerke bekannt", "Some drives have an unknown status");
        }
    }

    public string Hint => Empty ? L.T("Wähle unten ein BitLocker-Laufwerk aus, das Gimbo Locker verwalten soll.", "Choose a BitLocker drive below that Gimbo Locker should manage.")
        : L.T($"{LockedCount} von {Drives.Count} {(Drives.Count == 1 ? "verwaltetem Laufwerk" : "verwalteten Laufwerken")} gesperrt", $"{LockedCount} of {Drives.Count} managed {(Drives.Count == 1 ? "drive" : "drives")} locked") + (checkedAt is { } t ? L.T($" · geprüft um {t:HH:mm} Uhr", $" · checked at {t:HH:mm}") : "");

    /// <summary>Second line of the tray menu and its tooltip.</summary>
    public string OpenText => Empty ? L.T("Noch kein Laufwerk hinzugefügt", "No drive added yet") : Checking ? L.T("Status wird geprüft", "Checking the status") : AllLocked ? L.T("Alles zu", "All locked")
        : string.Join(", ", Drives.Where(d => !d.Locked).Select(d => d.Letter)) + (OpenCount == 0 ? L.T(" unbekannt", " unknown") : OpenCount == 1 && LockedCount == Drives.Count - 1 ? L.T(" ist offen", " is open") : L.T(" nicht gesperrt", " not locked"));

    void RaiseOverview()
    {
        foreach (var p in new[] { nameof(LockedCount), nameof(Empty), nameof(AllLocked), nameof(Fraction), nameof(Ring), nameof(Chip), nameof(Overall), nameof(Short), nameof(Title), nameof(Hint), nameof(OpenText) }) Raise(p);
    }

    // ---- what is running

    bool working, canCancel;
    string busyTitle = "", busyStatus = "";
    double busyFraction;
    Task refresh = Task.CompletedTask;
    CancellationTokenSource? work;

    /// <summary>One action at a time: start lock, buttons and tray must not interleave.</summary>
    public bool Working { get => working; private set { if (Set(ref working, value)) Raise(nameof(Ready)); } }
    public bool Ready => !working;
    public bool ShowBusy => busyTitle != "";
    public bool CanCancel => canCancel;
    public string BusyTitle => busyTitle;
    public string BusyStatus => busyStatus;
    public double BusyFraction => busyFraction;

    void SetBusy(string title, string status = "", double fraction = 0, bool cancel = false)
    {
        (busyTitle, busyStatus, busyFraction, canCancel) = (title, status, fraction, cancel);
        foreach (var p in new[] { nameof(BusyTitle), nameof(BusyStatus), nameof(BusyFraction), nameof(CanCancel), nameof(ShowBusy) }) Raise(p);
    }

    async Task<bool> Exclusive(Func<CancellationToken, Task<bool>> action)
    {
        StopClosing();   // a new action (e.g. a password prompt) must not be closed away
        if (Working) { Tell(L.T("Bitte kurz warten", "One moment"), L.T("Es läuft noch eine Aktion.", "Another action is still running."), Tone.Warn); return false; }
        Working = true;
        using var cts = work = new CancellationTokenSource();
        try
        {
            await refresh;
            return await action(cts.Token);
        }
        finally
        {
            work = null;
            SetBusy("");
            Working = false;
        }
    }

    void Cancel()
    {
        if (closing is not null) { StopClosing(); Log(L.T("Automatisches Schließen abgebrochen.", "Automatic closing cancelled.")); }
        else work?.Cancel();
    }

    // ---- start

    /// <param name="setupFailed">the silent setup gave up and started this program again (see DeinitializeSetup in GimboLocker.iss)</param>
    public async Task Start(bool setupFailed = false)
    {
        Log(L.T("Gimbo Locker gestartet. Administratorrechte aktiv.", "Gimbo Locker started. Administrator rights active."));
        stayOpen = setupFailed;
        if (setupFailed) Log(L.T("Update fehlgeschlagen: Das Setup wurde nicht fertig. Die bisherige Version läuft weiter.", "Update failed: the setup did not finish. The previous version goes on."), Tone.Error);
        var auto = ReadAutostart();
        // check before the start lock: with "nach dem Sperren schließen" the window would be gone before the check
        if (Settings.CheckUpdates) updateCheck = CheckForUpdate(false);
        if (unreadable)
            Tell(L.T("Gespeicherte Daten nicht lesbar", "Saved data not readable"), L.T("Gimbo Locker läuft mit Vorgaben weiter. Vor dem nächsten Speichern wird die alte Datei als „.bad“ kopiert.", "Gimbo Locker goes on with defaults. Before the next save the old file is copied as “.bad”."), Tone.Error, L.T("Protokoll ansehen", "Show log"), () => shell.Open("log"));
        if (Settings.AutoLockOnStart && !Empty)
        {
            Log(L.T("Sperren beim Programmstart ist eingeschaltet.", "Locking at program start is switched on."));
            await LockAll(false);   // reads the status itself: a click in between must not take its place
        }
        else await Refresh();
        // last, otherwise the message about the lock would replace it; a drive that stayed open is named first
        var open = Settings.AutoLockOnStart ? Drives.Where(d => !d.Locked && !d.Missing).ToList() : [];
        if (setupFailed)
            Tell((open.Count > 0 ? L.T($"{Letters(open)} nicht gesperrt. ", $"{Letters(open)} not locked. ") : "") + L.T("Update fehlgeschlagen", "Update failed"), L.T("Das Setup wurde nicht fertig. Bitte noch einmal versuchen oder das Setup von GitHub laden.", "The setup did not finish. Please try again or download the setup from GitHub."), Tone.Error);
        stayOpen = false;
        await Task.WhenAll(auto, updateCheck);
    }

    // ---- drives

    public Task Refresh()
    {
        if (Working) return Task.CompletedTask;
        return refresh.IsCompleted ? refresh = ReadAll() : refresh;
    }

    /// <summary>Card or window come up after a while: the drives may have changed outside the program.</summary>
    public void RefreshIfOld()
    {
        if (checkedAt is { } t && DateTime.Now - t > TimeSpan.FromSeconds(20)) _ = Refresh();
    }

    async Task ReadAll()
    {
        await ReadStates();
        await ReadVolumes();
    }

    async Task ReadStates()
    {
        var (states, error) = await drives.ReadStates();
        if (error is not null && !Empty) Log(L.T("BitLocker-Status nicht lesbar. ", "BitLocker status not readable. ") + error, Tone.Error);
        lockedLetters = [.. states.Where(x => x.Value == LockState.Locked).Select(x => x.Key)];
        foreach (var d in Drives) d.State = states.GetValueOrDefault(d.Letter, LockState.Unknown);
        checkedAt = DateTime.Now;
        RaiseOverview();
    }

    async Task ReadVolumes()
    {
        var volumes = await drives.ReadVolumes();
        foreach (var d in Drives) d.SetVolume(volumes.ContainsKey(d.Letter), volumes.GetValueOrDefault(d.Letter));
        var selected = Selected?.Letter;
        Available.Clear();
        foreach (var (letter, volume) in volumes)
        {
            bool locked = lockedLetters.Contains(letter);
            if (Drives.All(d => d.Letter != letter) && (locked || volume is not null)) Available.Add(new(letter, $"{letter}  ·  {(locked ? L.T("Gesperrt", "Locked") : volume!.Label)}"));
        }
        Selected = Available.FirstOrDefault(a => a.Letter == selected) ?? Available.FirstOrDefault();
        Raise(nameof(HasAvailable));
    }

    DriveChoice? selected;
    public DriveChoice? Selected { get => selected; set => Set(ref selected, value); }
    public bool HasAvailable => Available.Count > 0;

    public Task Add() => Exclusive(async _ =>
    {
        if (Selected is not { } choice || Store.NormalizeDrive(choice.Letter) == "") return false;
        Drives.Add(new DriveItem(choice.Letter));
        SaveDrives();
        Log(L.T($"{choice.Letter} zur Verwaltung hinzugefügt.", $"{choice.Letter} added."));
        await ReadAll();
        return true;
    });

    public Task Remove(DriveItem drive) => Exclusive(async _ =>
    {
        if (!shell.Confirm(L.T($"{drive.Letter} aus der Verwaltung entfernen?", $"Remove {drive.Letter} from the list?"), L.T("Das Laufwerk selbst bleibt, wie es ist. Es wird nicht entsperrt.", "The drive itself stays as it is. It is not unlocked."), L.T("Entfernen", "Remove"))) return false;
        Drives.Remove(drive);
        SaveDrives();
        Log(L.T($"{drive.Letter} aus der Verwaltung entfernt.", $"{drive.Letter} removed from the list."));
        RaiseOverview();
        await ReadVolumes();
        return true;
    });

    public async Task LockOne(DriveItem drive)
    {
        if (await Exclusive(async ct =>
                shell.Confirm(L.T($"{drive.Letter} jetzt sperren?", $"Lock {drive.Letter} now?"), L.T("Offene Dateien auf dem Laufwerk werden getrennt. Nicht Gespeichertes geht verloren.", "Open files on the drive are cut off. Unsaved work is lost."), L.T("Sperren", "Lock"), Tone.Warn)
                && await Lock([drive], ct)))
            await CloseAfterLock();
    }

    /// <summary>The drives may have been opened or unplugged outside the program since the last check.</summary>
    async Task ReadNow()
    {
        SetBusy(L.T("Prüfe den Status", "Checking the status"));
        await ReadAll();
        SetBusy("");
    }

    public async Task LockAll(bool ask = true)
    {
        if (await Exclusive(async ct =>
        {
            if (Empty) { Tell(L.T("Noch kein Laufwerk hinzugefügt", "No drive added yet"), "", Tone.Warn); return false; }
            await ReadNow();
            var missing = Drives.Where(d => d.Missing).ToList();
            if (missing.Count > 0) Log(L.T($"{Letters(missing)} übersprungen, nicht angeschlossen.", $"{Letters(missing)} skipped, not connected."));
            var targets = Drives.Where(d => !d.Locked && !d.Missing).ToList();
            if (targets.Count == 0)
            {
                if (ask) Tell(missing.Count == Drives.Count ? L.T("Kein verwaltetes Laufwerk ist angeschlossen", "No managed drive is connected") : missing.Count > 0 ? L.T("Alle angeschlossenen Laufwerke sind schon gesperrt", "All connected drives are already locked") : L.T("Alle Laufwerke sind schon gesperrt", "All drives are already locked"), "", missing.Count == Drives.Count ? Tone.Neutral : Tone.Ok);
                return !ask;
            }
            return (!ask || shell.Confirm(targets.Count == 1 ? L.T($"{targets[0].Letter} jetzt sperren?", $"Lock {targets[0].Letter} now?") : L.T($"{targets.Count} Laufwerke sperren?", $"Lock {targets.Count} drives?"),
                       L.T($"Offene Dateien auf {Letters(targets)} werden getrennt. Nicht Gespeichertes geht verloren.", $"Open files on {Letters(targets)} are cut off. Unsaved work is lost."), L.T("Sperren", "Lock"), Tone.Warn))
                   && await Lock(targets, ct);
        })) await CloseAfterLock();
    }

    static string Letters(IReadOnlyList<DriveItem> list) => list.Count < 2 ? string.Concat(list.Select(d => d.Letter))
        : string.Join(", ", list.Take(list.Count - 1).Select(d => d.Letter)) + L.T(" und ", " and ") + list[^1].Letter;

    /// <summary>true when every drive is confirmed as locked.</summary>
    async Task<bool> Lock(List<DriveItem> targets, CancellationToken ct)
    {
        var outputs = new Dictionary<DriveItem, string>();
        foreach (var d in targets)
        {
            if (ct.IsCancellationRequested) { Log(L.T("Sperren abgebrochen, der Rest bleibt, wie er ist.", "Locking cancelled, the rest stays as it is."), Tone.Warn); break; }
            SetBusy(L.T($"Sperre {d.Letter}", $"Locking {d.Letter}"), L.T($"{outputs.Count + 1} von {targets.Count}", $"{outputs.Count + 1} of {targets.Count}"), (double)outputs.Count / targets.Count, cancel: targets.Count > 1);
            Log(L.T($"Sperre {d.Letter} …", $"Locking {d.Letter} …"));
            outputs[d] = await drives.Lock(d.Letter);
        }
        if (outputs.Count == 0) return false;
        SetBusy(L.T("Prüfe den Status", "Checking the status"), "", 1);
        await ReadStates();   // one status check for all drives
        foreach (var (d, output) in outputs)
            if (d.Locked) Log(L.T($"{d.Letter} ist gesperrt, Status bestätigt.", $"{d.Letter} is locked, status confirmed."), Tone.Ok);
            else Log(L.T($"{d.Letter} nicht gesperrt. {output}", $"{d.Letter} not locked. {output}"), Tone.Error);
        await ReadVolumes();

        var failed = outputs.Keys.Where(d => !d.Locked).ToList();
        var done = outputs.Keys.Where(d => d.Locked).ToList();
        if (failed.Count > 0)
            Tell(L.T($"{Letters(failed)} nicht gesperrt", $"{Letters(failed)} not locked"), L.T("BitLocker hat das Sperren nicht bestätigt.", "BitLocker did not confirm the lock."), Tone.Error, L.T("Protokoll ansehen", "Show log"), () => shell.Open("log"));
        else
            Tell(done.Count == 1 ? L.T($"{done[0].Letter} gesperrt", $"{done[0].Letter} locked") : L.T($"{done.Count} Laufwerke gesperrt", $"{done.Count} drives locked"), done.Count == 1 ? L.T("Der Status ist bestätigt.", "The status is confirmed.") : L.T($"{Letters(done)} sind zu, der Status ist bestätigt.", $"{Letters(done)} are locked, the status is confirmed."), Tone.Ok);
        return failed.Count == 0 && done.Count == targets.Count;
    }

    public Task Unlock(DriveItem drive) => Exclusive(_ => Unlock([drive]));

    public Task UnlockAll() => Exclusive(async _ =>
    {
        await ReadNow();
        var targets = Drives.Where(d => d.Locked).ToList();
        if (targets.Count == 0) { Tell(L.T("Kein verwaltetes Laufwerk ist gesperrt", "No managed drive is locked"), "", Tone.Neutral); return false; }
        return await Unlock(targets);
    });

    /// <summary>One password prompt per drive, in order; "Abbrechen" ends the round.</summary>
    async Task<bool> Unlock(List<DriveItem> targets)
    {
        var done = new List<DriveItem>();
        bool failed = false;
        foreach (var d in targets)
        {
            string? error = null;
            do
            {
                SetBusy("");
                var password = shell.AskPassword(d.Letter, done.Count + 1, targets.Count, error);
                if (password is null) { Log(L.T($"Entsperren von {d.Letter} abgebrochen.", $"Unlocking {d.Letter} cancelled.")); goto end; }
                SetBusy(L.T($"Entsperre {d.Letter}", $"Unlocking {d.Letter}"), L.T($"{done.Count + 1} von {targets.Count}", $"{done.Count + 1} of {targets.Count}"), (double)done.Count / targets.Count);
                Log(L.T($"Entsperre {d.Letter} …", $"Unlocking {d.Letter} …"));
                error = await drives.Unlock(d.Letter, password);
                if (error is null) continue;
                failed = true;
                Log(L.T($"{d.Letter} nicht entsperrt. {error}", $"{d.Letter} not unlocked. {error}"), Tone.Error);
            } while (error is not null);
            d.State = LockState.Unlocked;   // BitLocker reported success
            lockedLetters.Remove(d.Letter);
            RaiseOverview();
            Log(L.T($"{d.Letter} ist entsperrt.", $"{d.Letter} is unlocked."), Tone.Ok);
            done.Add(d);
        }
        end:
        await (failed ? ReadAll() : ReadVolumes());   // after a failure the drive may be gone
        if (done.Count > 0) Tell(done.Count == 1 ? L.T($"{done[0].Letter} entsperrt", $"{done[0].Letter} unlocked") : L.T($"{done.Count} Laufwerke entsperrt", $"{done.Count} drives unlocked"), done.Count == 1 ? "" : L.T($"{Letters(done)} sind offen.", $"{Letters(done)} are open."), Tone.Ok);
        return done.Count == targets.Count;
    }

    // ---- close after locking

    CancellationTokenSource? closing;
    bool stayOpen;   // there is something to report first
    int actions;   // counts actions: a countdown belongs to the one before it
    internal int SecondMs = 1000;   // shorter in the self-test

    async Task CloseAfterLock()
    {
        if (!Settings.AutoClose || stayOpen) return;
        int mine = actions;
        await updateCheck;
        if (mine != actions || !Settings.AutoClose) return;
        if (HasUpdate) { Log(L.T("Automatisches Schließen ausgesetzt: ein Update liegt bereit.", "Automatic closing paused: an update is ready.")); return; }
        int seconds = Settings.AutoCloseSeconds;
        Log(L.T($"Schließt in {new Delay(seconds).Text}.", $"Closing in {new Delay(seconds).Text}."));
        using var cts = closing = new CancellationTokenSource();
        try
        {
            for (int left = seconds; left > 0; left--)
            {
                SetBusy(L.T("Schließt gleich", "Closing soon"), left == 1 ? L.T("noch 1 Sekunde", "1 second left") : L.T($"noch {left} Sekunden", $"{left} seconds left"), 1 - (double)left / seconds, cancel: true);
                await Task.Delay(SecondMs, cts.Token);
                if (cts.IsCancellationRequested) return;   // cancelled just when the second was over
                if (!Settings.AutoClose || HasUpdate) { StopClosing(); return; }
            }
        }
        catch (OperationCanceledException) { return; }
        StopClosing();
        shell.CloseWindow();
    }

    void StopClosing()
    {
        actions++;   // also a countdown that still waits for the update check
        if (closing is null) return;
        closing.Cancel();
        closing = null;
        SetBusy("");
    }

    // ---- settings with a question or a side effect

    public bool LockOnStart
    {
        get => Settings.AutoLockOnStart;
        set
        {
            if (value == Settings.AutoLockOnStart) return;
            StopClosing();
            if (!value || shell.Confirm(L.T("Beim Programmstart sperren?", "Lock at program start?"), L.T("Gimbo Locker sperrt dann nach jedem Start alle verwalteten Laufwerke. Offene Zugriffe werden dabei getrennt.", "Gimbo Locker then locks all managed drives after every start. Open files are cut off."), L.T("Einschalten", "Switch on"), Tone.Warn))
                Settings.AutoLockOnStart = value;
            Raise();
        }
    }

    bool autostartOn, autostartReady;
    /// <summary>Off while the task is read or changed: a second click in that time would get lost.</summary>
    public bool AutostartReady { get => autostartReady; private set => Set(ref autostartReady, value); }
    public bool AutostartOn
    {
        get => autostartOn;
        set { if (value != autostartOn) _ = SetAutostart(value); }
    }

    async Task ReadAutostart()
    {
        autostartOn = await autostart.Read();
        AutostartReady = true;
        Raise(nameof(AutostartOn));
    }

    async Task SetAutostart(bool on)
    {
        await Task.Yield();   // let the switch finish its click before a dialog comes up
        StopClosing();
        AutostartReady = false;
        if (on && !autostart.Allowed)
            shell.Info(L.T("Mit Windows starten geht nur mit dem Setup", "Start with Windows needs the setup version"), L.T("Die portable EXE liegt in einem Ordner, in den auch Programme ohne Adminrechte schreiben dürfen.", "The portable EXE is in a folder that programs without administrator rights can write to."));
        else if (await autostart.Set(on) is { } error)
        {
            Log(L.T("Autostart konnte nicht geändert werden. ", "Autostart could not be changed. ") + error, Tone.Error);
            Tell(L.T("Autostart nicht geändert", "Autostart not changed"), L.T("Der Grund steht im Protokoll.", "The log has the reason."), Tone.Error);
        }
        else
        {
            autostartOn = on;
            Log(on ? L.T("Autostart eingerichtet (Aufgabenplanung, mit Adminrechten).", "Autostart set up (Task Scheduler, with administrator rights).") : L.T("Autostart entfernt.", "Autostart removed."));
        }
        AutostartReady = true;
        Raise(nameof(AutostartOn));
    }

    // ---- updates

    internal Task updateCheck = Task.CompletedTask;
    AppRelease? update;
    bool searching;
    string updateHint = "";

    public bool HasUpdate => update is not null;
    bool Completing => update?.VersionText == VersionText;   // see AppUpdate.NeedsSetup
    public string UpdateButton => Completing ? L.T("Update abschließen", "Finish update") : $"Update {update?.VersionText}";
    public string UpdateHint => updateHint;
    public bool CanSearch => !searching;
    public IReadOnlyList<string> News => Completing ? [] : update?.News ?? [];
    public string NewsTitle => L.T($"Neuerungen in {update?.VersionText}", $"New in {update?.VersionText}");

    internal void ShowUpdate(AppRelease? release, string hint)
    {
        (update, updateHint) = (release, hint);
        foreach (var p in new[] { nameof(HasUpdate), nameof(UpdateButton), nameof(UpdateHint), nameof(News), nameof(NewsTitle) }) Raise(p);
    }

    public async Task CheckForUpdate(bool manual)
    {
        if (searching) return;
        searching = true;
        Raise(nameof(CanSearch));
        ShowUpdate(update, L.T("Sieht nach …", "Checking …"));
        try
        {
            using var http = AppUpdate.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(30);   // only the check; the download keeps the long limit
            var release = await AppUpdate.CheckAsync(http);
            var current = Version.Parse(VersionText);
            bool complete = release?.Version == current && AppUpdate.NeedsSetup(exe);
            if (release is null || release.Version < current || release.Version == current && !complete)
            {
                ShowUpdate(null, L.T($"Aktuell, geprüft um {DateTime.Now:HH:mm} Uhr.", $"Up to date, checked at {DateTime.Now:HH:mm}."));
                if (manual) Log(L.T($"Gimbo Locker {VersionText} ist aktuell.", $"Gimbo Locker {VersionText} is up to date."));
                return;
            }
            ShowUpdate(release, complete ? L.T("Das Update ist fast fertig: Einmal muss noch das Setup laufen, es legt fehlende Programmdateien in den Programmordner.", "The update is almost done: the setup has to run once more to put missing files into the program folder.")
                : L.T($"Neue Version {release.VersionText} verfügbar.", $"New version {release.VersionText} available."));
            Log(complete ? L.T("Update abschließen: Das Setup muss noch einmal laufen.", "Finish update: the setup has to run once more.") : L.T($"Update verfügbar: Gimbo Locker {release.VersionText} (installiert: {VersionText}).", $"Update available: Gimbo Locker {release.VersionText} (installed: {VersionText})."), Tone.Warn);
            if (!manual && !shell.WindowShown && Settings.Notifications)
                shell.Toast(complete ? L.T("Update abschließen", "Finish update") : L.T($"Version {release.VersionText} ist da", $"Version {release.VersionText} is here"), complete ? L.T("Einmal muss noch das Setup laufen.", "The setup has to run once more.") : L.T("Bereit zum Installieren.", "Ready to install."),
                    Tone.Warn, L.T("Aktualisieren", "Update"), () => _ = InstallUpdate());
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException)
        {
            ShowUpdate(update, L.T("Nachsehen hat nicht geklappt. ", "Checking did not work. ") + ex.Message);
            if (manual) Log(L.T("Update-Prüfung fehlgeschlagen: ", "Update check failed: ") + ex.Message, Tone.Error);
        }
        finally
        {
            searching = false;
            Raise(nameof(CanSearch));
        }
    }

    public Task InstallUpdate() => Exclusive(async ct =>
    {
        if (update is not { } release) return false;
        if (AppUpdate.IsDevBuild(exe)) { shell.Info(L.T("Kein Update aus dem Bau-Ordner", "No update from the build folder"), L.T("Diese Fassung aktualisiert sich nicht selbst.", "This build does not update itself.")); return false; }
        if (!shell.Confirm(Completing ? L.T("Update abschließen?", "Finish the update?") : L.T($"Gimbo Locker {release.VersionText} installieren?", $"Install Gimbo Locker {release.VersionText}?"), L.T("Das Update wird geladen und geprüft. Danach startet das Programm neu.", "The update is downloaded and checked. Then the program restarts."), L.T("Aktualisieren", "Update"))) return false;
        try
        {
            Log(L.T($"Lade Update {release.VersionText} …", $"Downloading update {release.VersionText} …"));
            SetBusy($"Update {release.VersionText}", L.T("wird geladen", "downloading"), 0, cancel: true);
            using var http = AppUpdate.CreateClient();
            var progress = new Progress<double>(p => { if (work is not null) SetBusy($"Update {release.VersionText}", L.T($"{p:P0} geladen", $"{p:P0} downloaded"), p, cancel: true); });
            Action next;
            if (AppUpdate.IsInstalled(exe))
            {
                var setup = await AppUpdate.PrepareSetupAsync(http, release, exe, progress, ct);
                next = () => AppUpdate.RunSetup(setup);
            }
            else
            {
                var newExe = await AppUpdate.PrepareAsync(http, release, exe, progress, ct);
                AppUpdate.Swap(exe, newExe);
                next = () => AppUpdate.StartSwapped(exe);
            }
            Log(L.T("Update geprüft, Gimbo Locker startet neu …", "Update checked, Gimbo Locker restarts …"), Tone.Ok);
            shell.Quit(next);
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { Log(L.T("Update abgebrochen. Es wurde nichts geändert.", "Update cancelled. Nothing was changed.")); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or IOException or UnauthorizedAccessException or InvalidDataException or System.ComponentModel.Win32Exception)
        {
            Log(L.T("Update fehlgeschlagen: ", "Update failed: ") + ex.Message, Tone.Error);
            Tell(L.T("Update fehlgeschlagen", "Update failed"), ex.Message, Tone.Error);
        }
        return false;
    });

    // ---- about

    List<ChangelogEntry>? changelog;
    List<ChangelogEntry> Changes => changelog ??= Changelog.Embedded();
    public ChangelogEntry? CurrentChanges => Changes.FirstOrDefault();
    public IReadOnlyList<ChangelogEntry> EarlierChanges => [.. Changes.Skip(1)];

    // ---- language

    public int LanguageIndex { get => (int)Settings.Language; set => Settings.Language = (UiLanguage)value; }

    /// <summary>After a change of language every computed text is read again; lines already in the log stay as they were.</summary>
    public async Task LanguageChanged()
    {
        changelog = null;
        Delays = [.. Delays.Select(d => d with { })];
        ShowUpdate(update, "");
        Notice = "";
        foreach (var d in Drives) d.Refresh();
        Raise(null);
        if (!Working) await ReadVolumes();
    }
}
