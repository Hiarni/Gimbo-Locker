using System.Windows;
using System.Windows.Threading;
using GimboLocker.Views;
using GimboLocker.Controls;
using Microsoft.Win32;

namespace GimboLocker;

/// <summary>Windows, tray icon and notifications around the <see cref="Model"/>.</summary>
public partial class App : Application, IShell
{
    Mutex? instance;
    Model model = null!;
    MainWindow window = null!;
    Tray tray = null!;

    /// <param name="instance">held by this program; freed before the setup or a new version starts</param>
    internal void Begin(IDrives drives, Store store, Mutex? instance, string[] args)
    {
        this.instance = instance;
        DispatcherUnhandledException += (_, e) =>
        {
            e.Handled = true;
            model?.Log(L.T("Unerwarteter Fehler: ", "Unexpected error: ") + e.Exception.Message, Tone.Error);
        };
        string exe = Environment.ProcessPath!;
        bool updated = args.Contains("--updated");
        AppUpdate.CleanupOld(exe);
        // the setup that started this version is still in use for a moment
        if (updated) _ = Task.Delay(TimeSpan.FromMinutes(1)).ContinueWith(_ => AppUpdate.CleanupOld(exe));

        model = new Model(drives, this, store, exe);
        L.Set(model.Settings.Language);
        ApplyTheme();
        model.Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppSettings.Language)) Dispatcher.BeginInvoke(ChangeLanguage);
            else if (e.PropertyName == nameof(AppSettings.Theme)) ApplyTheme();
        };
        SystemEvents.UserPreferenceChanged += WindowsChanged;
        MainWindow = window = NewWindow();
        tray = new Tray(model, Open, Leave);
        if (!model.Settings.StartMinimized || updated) window.Show();
        _ = model.Start(args.Contains("--update-failed"));
    }

    void ApplyTheme() => Design.Apply(model.Settings.Theme switch
    {
        ThemeChoice.Light => Look.Light,
        ThemeChoice.Warm => Look.Warm,
        ThemeChoice.System => Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0 ? Look.Dark : Look.Light,
        _ => Look.Dark,
    });

    /// <summary>"Automatic" follows Windows while the program runs.</summary>
    void WindowsChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General) Dispatcher.BeginInvoke(ApplyTheme);
    }

    MainWindow NewWindow()
    {
        var w = new MainWindow(model);
        w.Asked += CloseWindow;
        w.ExitClicked += Leave;
        return w;
    }

    /// <summary>The texts are read when a window is built: build it again in the same place.</summary>
    void ChangeLanguage()
    {
        L.Set(model.Settings.Language);
        var old = window;
        bool shown = old.IsVisible;
        old.ReallyClose = true;
        old.Close();   // saves the place for the new window
        MainWindow = window = NewWindow();
        if (shown) window.Show();
        tray.DropCard();
        _ = model.LanguageChanged();
    }

    // ---- open, hide, exit

    /// <summary>From the tray, a notification or a second start of the program.</summary>
    internal void Open(string? page, string? tab)
    {
        if (tab is not null) model.Tab = tab;
        if (page is not null) model.Page = page;
        window.Show();
        if (window.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(window);
        window.Activate();
        model.RefreshIfOld();
    }

    public void CloseWindow()
    {
        if (!model.Settings.CloseToTray) { Leave(); return; }
        bool shown = window.IsVisible;
        window.Hide();
        if (!shown || model.Settings.TrayHintShown || !model.Settings.Notifications) return;
        model.Settings.TrayHintShown = true;
        Toast(L.T("Läuft im Infobereich weiter", "Keeps running in the notification area"),
            L.T("Ein Klick auf das Symbol zeigt deine Laufwerke. Diese Meldung kommt nur einmal.", "A click on the icon shows your drives. This message appears only once."), Tone.Neutral);
    }

    void Leave()
    {
        if (model.Working && !Dialog.Ask(L.T("Trotzdem beenden?", "Exit anyway?"), L.T("Es läuft noch eine Aktion. Sie wird dabei nicht zu Ende geführt.", "An action is still running. It will not be finished."), L.T("Beenden", "Exit"), Tone.Warn)) return;
        Quit(() => { });
    }

    public void Quit(Action next)
    {
        // the setup refuses to run while the lock exists, and a new version would wait for it
        instance?.ReleaseMutex();
        instance?.Dispose();
        try { next(); }
        catch
        {
            // e.g. the setup was blocked: the program goes on, so it takes its lock back
            if (instance is not null) instance = new Mutex(true, Program.InstanceName);
            throw;
        }
        instance = null;
        window.ReallyClose = true;
        window.Close();
        GimboLocker.Views.Toast.CloseAll();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= WindowsChanged;
        tray?.Dispose();
        base.OnExit(e);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        window.ReallyClose = true;   // Windows shuts down or the setup asks to close
        base.OnSessionEnding(e);
    }

    // ---- IShell

    public bool WindowShown => window is { Shown: true };
    public bool Confirm(string title, string text, string yes, Tone tone = Tone.Neutral) => Dialog.Ask(title, text, yes, tone);
    public void Info(string title, string text) => Dialog.Info(title, text);
    public string? AskPassword(string drive, int number, int count, string? error) => Dialog.AskPassword(drive, number, count, error);
    void IShell.Open(string page, string? tab) => Open(page, tab);

    public void Toast(string title, string text, Tone tone, string? action = null, Action? click = null) =>
        GimboLocker.Views.Toast.Show(new Toast(title, text, tone, () => Open(null, null), action, click));
}
