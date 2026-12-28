using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using GimboLocker.Controls;
using Wpf.Ui.Controls;
using Button = System.Windows.Controls.Button;
using PasswordBox = Wpf.Ui.Controls.PasswordBox;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboLocker.Views;

/// <summary>Question, message or password prompt in the style of the app.</summary>
public sealed class Dialog : Window
{
    static readonly ResourceDictionary Res = Application.Current.Resources;
    readonly PasswordBox? password;

    public static bool Ask(string title, string text, string yes, Tone tone) => new Dialog(title, text, yes, L.T("Abbrechen", "Cancel"), tone).Run();
    public static void Info(string title, string text) => new Dialog(title, text, "OK", null, Tone.Neutral).Run();

    /// <summary>null = cancelled.</summary>
    public static string? AskPassword(string drive, int number, int count, string? error)
    {
        var d = Password(drive, number, count, error);
        return d.Run() ? d.password!.Password : null;
    }

    internal static Dialog Password(string drive, int number, int count, string? error) => new(L.T($"Laufwerk {drive} entsperren", $"Unlock drive {drive}"),
        L.T("Kennwort eingeben. Es wird nur an BitLocker übergeben und nie gespeichert.", "Enter the password. It is only passed to BitLocker and never saved."),
        L.T("Entsperren", "Unlock"), L.T("Abbrechen", "Cancel"), error is null ? Tone.Neutral : Tone.Error,
        count > 1 ? L.T($" · LAUFWERK {number} VON {count}", $" · DRIVE {number} OF {count}") : "", true, error);

    internal Dialog(string title, string text, string yes, string? no, Tone tone, string head = "", bool askPassword = false, string? error = null)
    {
        Title = "Gimbo Locker";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        SizeToContent = SizeToContent.Height;
        Width = 504;
        UseLayoutRounding = true;
        FontFamily = (FontFamily)Res["UiFont"];

        var ok = new Button { Content = yes, Style = (Style)Res["GoButton"], Height = 36, MinWidth = 96, IsDefault = true, IsCancel = no is null };
        ok.Click += (_, _) => DialogResult = true;

        var panel = new StackPanel { Margin = new Thickness(28, 26, 28, 22) };
        var caps = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        var dot = new Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 0, 10, 0), Fill = Design.Brush(tone) };
        if (tone == Tone.Neutral) dot.SetResourceReference(Shape.FillProperty, "AccentGrad");
        caps.Children.Add(dot);
        caps.Children.Add(new TextBlock { Text = "GIMBO LOCKER" + head, Style = (Style)Res["Caps"] });
        panel.Children.Add(caps);
        var body = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 14, LineHeight = 21 };
        body.SetResourceReference(TextBlock.ForegroundProperty, "Text1");   // not read once: the design may change while the question is open
        body.Inlines.Add(new Bold(new Run(title)));
        body.Inlines.Add(new LineBreak());
        var small = new Run(text);
        small.SetResourceReference(TextElement.ForegroundProperty, "Text2");
        body.Inlines.Add(small);
        panel.Children.Add(body);
        if (askPassword)
        {
            password = new PasswordBox { Margin = new Thickness(0, 14, 0, 0), PlaceholderText = L.T("BitLocker-Kennwort", "BitLocker password"), Icon = new SymbolIcon { Symbol = SymbolRegular.Key24 } };
            AutomationProperties.SetName(password, password.PlaceholderText);
            ok.IsEnabled = false;
            password.PasswordChanged += (_, _) => ok.IsEnabled = password.Password.Length > 0;
            panel.Children.Add(password);
        }
        if (error is not null) panel.Children.Add(new TextBlock { Text = error, Margin = new Thickness(2, 8, 0, 0), Style = (Style)Res["Muted"], Foreground = Design.Brush(Tone.Error), TextWrapping = TextWrapping.Wrap });

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
        if (no is not null) buttons.Children.Add(new Button { Content = no, Style = (Style)Res["Ghost"], Height = 36, MinWidth = 96, Margin = new Thickness(0, 0, 10, 0), IsCancel = true });
        buttons.Children.Add(ok);
        panel.Children.Add(buttons);

        var box = new Border { Margin = new Thickness(16), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Child = panel };
        box.SetResourceReference(Border.BackgroundProperty, "Bg2");
        box.SetResourceReference(Border.BorderBrushProperty, "Stroke2");
        box.SetResourceReference(EffectProperty, "ShadowDialog");
        Content = box;
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        Loaded += (_, _) => { if (password is null) ok.Focus(); else password.Focus(); };
    }

    bool Run()
    {
        if (Application.Current.MainWindow is MainWindow { Shown: true } owner) (Owner, WindowStartupLocation) = (owner, WindowStartupLocation.CenterOwner);
        else
        {
            // asked from the notification area: nothing of the app is on the screen
            (WindowStartupLocation, ShowInTaskbar, Topmost) = (WindowStartupLocation.CenterScreen, true, true);
            Loaded += (_, _) => Activate();
        }
        return ShowDialog() == true;
    }
}
