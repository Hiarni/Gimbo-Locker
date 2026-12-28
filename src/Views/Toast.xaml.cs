using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using GimboLocker.Controls;
using Wpf.Ui.Controls;

namespace GimboLocker.Views;

/// <summary>Notification at the bottom right: takes no focus, closes after 9 s (not while the mouse is on it), at most three at once.</summary>
public partial class Toast : Window
{
    static readonly List<Toast> open = [];
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(9) };
    readonly Action? action;
    bool closing;

    /// <param name="click">click on the notification</param>
    /// <param name="action">click on its button; without it the button does the same as <paramref name="click"/></param>
    internal Toast(string title, string text, Tone tone, Action click, string? button = null, Action? action = null)
    {
        InitializeComponent();
        this.action = action;
        TitleText.Text = title;
        BodyText.Text = text;
        if (text == "") BodyText.Visibility = Visibility.Collapsed;
        Ico.Symbol = tone switch { Tone.Ok => SymbolRegular.CheckmarkCircle24, Tone.Warn => SymbolRegular.Alert24, Tone.Error => SymbolRegular.ErrorCircle24, _ => SymbolRegular.Pin24 };
        if (tone == Tone.Neutral) Ico.SetResourceReference(ForegroundProperty, "Text1");
        else Ico.Foreground = Design.Brush(tone);
        var color = tone == Tone.Neutral ? Design.Color("Accent") : Design.Brush(tone).Color;
        Head.Background = new LinearGradientBrush(Color.FromArgb(0x3D, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B), new Point(0, 0), new Point(1, 1));
        if (button is not null) (ActionButton.Content, ActionButton.Visibility) = (button, Visibility.Visible);

        SourceInitialized += (_, _) =>
        {
            const int exStyle = -20, noActivate = 0x08000000, toolWindow = 0x00000080;   // never the focus, not in Alt+Tab
            var h = new WindowInteropHelper(this).Handle;
            SetWindowLong(h, exStyle, GetWindowLong(h, exStyle) | noActivate | toolWindow);
        };
        Loaded += (_, _) =>
        {
            Restack();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        };
        timer.Tick += (_, _) => FadeOut();
        MouseEnter += (_, _) => timer.Stop();
        MouseLeave += (_, _) => timer.Start();
        MouseLeftButtonUp += (_, _) => { FadeOut(); click(); };   // buttons keep their click to themselves
        Closed += (_, _) => { timer.Stop(); open.Remove(this); Restack(); };
    }

    public static void Show(Toast toast)
    {
        // those already fading do not count, several may come at once
        foreach (var t in open.Where(t => !t.closing).SkipLast(2).ToList()) t.FadeOut();
        toast.Opacity = 0;
        open.Add(toast);
        toast.Show();
        toast.timer.Start();
    }

    public static void CloseAll()
    {
        foreach (var t in open.ToList()) t.Close();
    }

    static void Restack()
    {
        var area = SystemParameters.WorkArea;
        double bottom = area.Bottom - 4;
        for (int i = open.Count - 1; i >= 0; i--)
        {
            var t = open[i];
            if (!t.IsLoaded) continue;
            t.Left = area.Right - t.ActualWidth - 4;
            t.Top = bottom - t.ActualHeight;
            bottom = t.Top + 24;   // the shadow margins may overlap
        }
    }

    void FadeOut()
    {
        if (closing) return;
        closing = true;
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }

    void Close_Click(object sender, RoutedEventArgs e) => FadeOut();

    void Action_Click(object sender, RoutedEventArgs e)
    {
        FadeOut();   // first: the action may open a question and wait for it
        action?.Invoke();
    }

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
}
