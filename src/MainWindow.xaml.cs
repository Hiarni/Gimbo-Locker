using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Threading;
using GimboLocker.Views;

namespace GimboLocker;

public partial class MainWindow : Window
{
    readonly Model model;
    readonly Dictionary<string, UserControl> pages = [];
    readonly DispatcherTimer noticeTimer = new();
    IInputElement? focused;   // before an action

    /// <summary>Set before closing for good; otherwise <see cref="Asked"/> decides.</summary>
    public bool ReallyClose { get; set; }

    /// <summary>The X was pressed.</summary>
    public event Action? Asked;
    public event Action? ExitClicked;

    public bool Shown => IsVisible && WindowState != WindowState.Minimized;

    public MainWindow(Model model)
    {
        InitializeComponent();
        DataContext = this.model = model;
        FitToScreen();
        RestorePlace(model.Settings.Window);
        ShowPage();
        ShowMaximized();
        noticeTimer.Tick += (_, _) => model.Notice = "";
        model.PropertyChanged += OnModel;
        StateChanged += (_, _) => ShowMaximized();
        Closed += (_, _) =>
        {
            noticeTimer.Stop();
            model.PropertyChanged -= OnModel;
            // after a change of language the model lives on: the old window must not keep listening
            foreach (var page in pages.Values) page.DataContext = null;
            DataContext = null;
        };
    }

    void OnModel(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Model.Page)) ShowPage();
        else if (e.PropertyName == nameof(Model.ShowBusy)) Taskbar.ProgressState = model.ShowBusy ? TaskbarItemProgressState.Normal : TaskbarItemProgressState.None;
        else if (e.PropertyName == nameof(Model.Notice))
        {
            noticeTimer.Stop();
            if (model.Notice == "") return;
            noticeTimer.Interval = TimeSpan.FromSeconds(model.NoticeTone == Tone.Error ? 20 : 10);
            noticeTimer.Start();
            // screen readers: WPF does not report the new text by itself
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => UIElementAutomationPeer.CreatePeerForElement(NoticeText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged));
        }
        // an action disables the buttons, and a disabled one loses the keyboard focus
        else if (e.PropertyName == nameof(Model.Working) && model.Working) focused = Keyboard.FocusedElement;
        else if (e.PropertyName == nameof(Model.Working))
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (IsActive && Keyboard.FocusedElement is null or Window && focused is UIElement { IsVisible: true, IsEnabled: true } last && GetWindow(last) == this) last.Focus();
                focused = null;
            });
    }

    void ShowPage()
    {
        if (!pages.TryGetValue(model.Page, out var page))
        {
            page = model.Page switch { "log" => new LogView(), "settings" => new SettingsView(), _ => new HomeView() };
            page.DataContext = model;
            pages[model.Page] = page;
        }
        Host.Content = page;
    }

    void ShowMaximized()
    {
        bool max = WindowState == WindowState.Maximized;
        Root.Margin = new Thickness(max ? 7 : 0);   // a maximised WindowChrome reaches over the edge of the screen
        MaxButton.Content = max ? "\uE923" : "\uE922";
        MaxButton.ToolTip = max ? L.T("Verkleinern", "Restore") : L.T("Maximieren", "Maximise");
        AutomationProperties.SetName(MaxButton, (string)MaxButton.ToolTip);
    }

    void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void Close_Click(object sender, RoutedEventArgs e) => Close();
    void CloseNotice_Click(object sender, RoutedEventArgs e) => model.Notice = "";

    // not Click: screen readers only select the entry
    void Exit_Checked(object sender, RoutedEventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        ((RadioButton)sender).IsChecked = false;
        ExitClicked?.Invoke();
    });

    protected override void OnClosing(CancelEventArgs e)
    {
        SavePlace();
        if (!ReallyClose)
        {
            e.Cancel = true;
            // after this event: a window that is closing can neither be hidden nor closed again
            Dispatcher.BeginInvoke(() => Asked?.Invoke());
        }
        base.OnClosing(e);
    }

    void SavePlace()
    {
        var r = RestoreBounds;
        if (r.IsEmpty) return;
        model.Settings.Window = new WindowPlace { Left = r.Left, Top = r.Top, Width = r.Width, Height = r.Height, Maximized = WindowState == WindowState.Maximized };
        model.SaveSettings();
    }

    public void ResetPlace()
    {
        WindowState = WindowState.Normal;
        (Width, Height) = (1240, 840);
        FitToScreen();
        var area = SystemParameters.WorkArea;
        (Left, Top) = (area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
    }

    // small laptops or high scaling: never start larger than the screen
    void FitToScreen()
    {
        var area = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
    }

    void RestorePlace(WindowPlace? p)
    {
        if (p == null || p.Width < MinWidth || p.Height < MinHeight || double.IsNaN(p.Left) || double.IsNaN(p.Top)) return;
        // only if the window is still on an existing screen
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!screen.IntersectsWith(new Rect(p.Left + 40, p.Top + 10, Math.Max(1, p.Width - 80), 40))) return;
        WindowStartupLocation = WindowStartupLocation.Manual;
        // saved on a larger screen: fit it into the work area; on a second screen the area of all screens counts
        var work = SystemParameters.WorkArea;
        var area = work.Contains(new Point(p.Left + p.Width / 2, p.Top + p.Height / 2)) ? work : screen;
        Width = Math.Max(MinWidth, Math.Min(p.Width, area.Width));
        Height = Math.Max(MinHeight, Math.Min(p.Height, area.Height));
        Left = Math.Clamp(p.Left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(p.Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
        if (p.Maximized) WindowState = WindowState.Maximized;
    }
}
