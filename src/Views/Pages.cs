using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace GimboLocker.Views;

public partial class HomeView : UserControl
{
    public HomeView() => InitializeComponent();
}

public partial class LogView : UserControl
{
    public LogView() => InitializeComponent();

    void Copy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(string.Join(Environment.NewLine, ((Model)DataContext).LogLines.Select(l => $"{l.Time}  {l.Text}"))); }
        catch (ExternalException) { ((Model)DataContext).Notice = L.T("Kopieren hat nicht geklappt, ein anderes Programm hält die Zwischenablage.", "Copying did not work, another program holds the clipboard."); }
    }
}

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        VersionCard.Header = L.T($"Installiert: Version {Model.VersionText}", $"Installed: version {Model.VersionText}");
        AboutVersion.Text = $"Version {Model.VersionText} · MIT · © 2026 Hiarni";
        DataContextChanged += (_, _) =>
        {
            if (DataContext is not Model m) return;
            CurrentTitle.Text = L.T($"Neuerungen in {m.CurrentChanges?.Version}", $"New in {m.CurrentChanges?.Version}");
            EarlierTitle.Text = L.T($"Frühere Versionen · {m.EarlierChanges.Count}", $"Earlier versions · {m.EarlierChanges.Count}");
        };
    }

    void ResetWindow_Click(object sender, RoutedEventArgs e) => ((MainWindow)Window.GetWindow(this)).ResetPlace();

    void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        UserRights.Run(Store.DefaultFolder, () => Directory.CreateDirectory(Store.DefaultFolder));
        Explorer(Store.DefaultFolder);
    }

    void GitHub_Click(object sender, RoutedEventArgs e) => Explorer("https://github.com/Hiarni/Gimbo-Locker");

    // through the Explorer: the browser must not inherit the administrator rights of this program
    static void Explorer(string target) =>
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"\"{target}\"") { UseShellExecute = false })?.Dispose();

    void Licenses_Click(object sender, RoutedEventArgs e)
    {
        if (LicenseText.Text == "")
            foreach (var name in new[] { "license", "notices" })
            {
                using var r = new StreamReader(typeof(SettingsView).Assembly.GetManifestResourceStream(name)!);
                LicenseText.Text += r.ReadToEnd().Trim() + "\n\n\n";
            }
        LicenseText.Visibility = LicenseText.IsVisible ? Visibility.Collapsed : Visibility.Visible;
    }
}
