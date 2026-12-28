using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using GimboLocker.Controls;
using Wpf.Ui.Controls;
using Forms = System.Windows.Forms;
using MenuItem = System.Windows.Controls.MenuItem;
using TextBlock = System.Windows.Controls.TextBlock;

namespace GimboLocker.Views;

/// <summary>Icon in the notification area: click = card, double click = window, right click = menu.</summary>
public sealed class Tray : IDisposable
{
    readonly Forms.NotifyIcon icon;
    readonly Model model;
    readonly Action<string?, string?> open;
    readonly Action exit;
    TrayCard? card;
    ContextMenu? menu;
    DateTime lastDouble;
    bool cardWasOpen;   // when the mouse button went down: the click that closes the card must not open it again

    public Tray(Model model, Action<string?, string?> open, Action exit)
    {
        (this.model, this.open, this.exit) = (model, open, exit);
        using var ico = Application.GetResourceStream(new Uri("/assets/gimbo-locker.ico", UriKind.Relative)).Stream;
        icon = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(ico, Forms.SystemInformation.SmallIconSize), Visible = true };
        icon.MouseDown += (_, _) => cardWasOpen = card is { IsVisible: true } || card is not null && (DateTime.UtcNow - card.HiddenAt).TotalMilliseconds < 400;
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) ToggleCard();
            else if (e.Button == Forms.MouseButtons.Right) ShowMenu();
        };
        icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button != Forms.MouseButtons.Left) return;
            lastDouble = DateTime.UtcNow;
            card?.Dismiss();
            open(null, null);
        };
        model.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(Model.OpenText) or nameof(Model.BusyTitle) or null) ShowStatus(); };
        ShowStatus();
    }

    void ShowStatus()
    {
        var text = "Gimbo Locker · " + (model.ShowBusy ? model.BusyTitle : model.OpenText);
        icon.Text = text.Length > 127 ? text[..127] : text;   // more is an error in Windows
    }

    void ToggleCard()
    {
        if (cardWasOpen) { card?.Dismiss(); return; }
        var cursor = Forms.Cursor.Position;
        // the first click of a double click must not flash the card: wait a little
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime * 0.6) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if ((DateTime.UtcNow - lastDouble).TotalMilliseconds < Forms.SystemInformation.DoubleClickTime * 2) return;
            ShowCard(cursor);
        };
        timer.Start();
    }

    void ShowCard(System.Drawing.Point at)
    {
        model.RefreshIfOld();
        if (card is null)
        {
            card = new TrayCard(model, () => open(null, null));
            card.Closed += (_, _) => card = null;   // Alt+F4: a closed window cannot be shown again
        }
        card.ShowAt(at);
    }

    void ShowMenu()
    {
        card?.Dismiss();
        model.RefreshIfOld();
        if (menu is { IsOpen: true }) menu.IsOpen = false;
        menu = BuildMenu();
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
        // without the foreground the menu stays open on a click beside it, and arrow keys and Esc do nothing
        if (PresentationSource.FromVisual(menu) is HwndSource source) SetForegroundWindow(source.Handle);
    }

    internal ContextMenu BuildMenu()
    {
        var m = new ContextMenu { MinWidth = 280 };
        var head = new StackPanel { Margin = new Thickness(0, 2, 0, 2) };
        head.Children.Add(new TextBlock { Text = model.ShowBusy ? model.BusyTitle : L.T($"{model.Chip} gesperrt", $"{model.Chip} locked"), FontWeight = FontWeights.SemiBold });
        head.Children.Add(new TextBlock { Text = model.OpenText, FontSize = 11.5, Margin = new Thickness(0, 2, 0, 0), Foreground = Design.Brush(Tone.Neutral) });
        m.Items.Add(new MenuItem
        {
            Header = head,
            Icon = new SymbolIcon { Symbol = model.AllLocked ? SymbolRegular.LockClosed24 : SymbolRegular.LockOpen24, FontSize = 16, Foreground = Design.Brush(model.Overall) },
            Focusable = false,
            IsHitTestVisible = false,
        });
        m.Items.Add(new Separator());
        var first = Item(L.T("Gimbo Locker öffnen", "Open Gimbo Locker"), SymbolRegular.WindowNew24, () => open(null, null));
        first.FontWeight = FontWeights.SemiBold;
        m.Items.Add(first);
        m.Items.Add(Item(L.T("Laufwerke anzeigen", "Show drives"), SymbolRegular.HardDrive20, () => ShowCard(Forms.Cursor.Position)));
        m.Items.Add(new Separator());
        m.Items.Add(Item(L.T("Alle sperren", "Lock all"), SymbolRegular.LockClosed24, () => _ = model.LockAll(), model.Ready && !model.Empty));
        m.Items.Add(Item(L.T("Alle entsperren …", "Unlock all …"), SymbolRegular.LockOpen24, () => _ = model.UnlockAll(), model.Ready && !model.Empty));
        if (model.CanCancel) m.Items.Add(Item(L.T("Abbrechen", "Cancel"), SymbolRegular.Dismiss24, () => model.CancelCommand.Execute(null)));
        m.Items.Add(new Separator());
        m.Items.Add(model.HasUpdate
            ? Item(model.UpdateButton + " …", SymbolRegular.ArrowDownload24, () => _ = model.InstallUpdate(), model.Ready)
            : Item(L.T("Nach Updates suchen", "Check for updates"), SymbolRegular.ArrowSync24, () => { open("settings", "update"); _ = model.CheckForUpdate(true); }));
        m.Items.Add(Item(L.T("Protokoll", "Log"), SymbolRegular.TextBulletListSquare24, () => open("log", null)));
        m.Items.Add(Item(L.T("Einstellungen", "Settings"), SymbolRegular.Settings24, () => open("settings", null)));
        m.Items.Add(new Separator());
        m.Items.Add(Item(L.T("Beenden", "Exit"), SymbolRegular.Power24, exit));
        return m;
    }

    static MenuItem Item(string text, SymbolRegular symbol, Action click, bool enabled = true)
    {
        var item = new MenuItem { Header = text, IsEnabled = enabled, Icon = new SymbolIcon { Symbol = symbol, FontSize = 16 } };
        item.Click += (_, _) => click();
        return item;
    }

    /// <summary>After a change of language the card is built again on the next click.</summary>
    public void DropCard()
    {
        card?.Close();
        card = null;
    }

    public void Dispose()
    {
        if (menu is not null) menu.IsOpen = false;
        DropCard();
        icon.Dispose();   // otherwise the icon stays until the mouse passes over it
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
}
