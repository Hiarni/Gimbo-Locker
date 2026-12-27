using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace GimboLocker.Views;

/// <summary>Card at the notification area (left click on the icon); closes when it loses the focus.</summary>
public partial class TrayCard : Window
{
    /// <summary>See Tray.cardWasOpen.</summary>
    public DateTime HiddenAt { get; private set; }

    public TrayCard(Model model, Action open)
    {
        InitializeComponent();
        DataContext = model;
        OpenButton.Click += (_, _) => { Dismiss(); open(); };
        Deactivated += (_, _) => Dismiss();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Dismiss(); };
    }

    public void Dismiss()
    {
        if (!IsVisible) return;
        HiddenAt = DateTime.UtcNow;
        Hide();
    }

    /// <summary>At the edge of the work area next to the cursor, where the taskbar is.</summary>
    public void ShowAt(System.Drawing.Point cursor)
    {
        var screen = System.Windows.Forms.Screen.FromPoint(cursor);
        var (work, bounds) = (screen.WorkingArea, screen.Bounds);
        // show invisibly first, so size and DPI of that screen are known; all in pixels, WPF converts Left/Top wrongly with mixed scaling
        Opacity = 0;
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        Move(hwnd, work.Left, work.Top);
        Show();
        UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(this);
        double w = ActualWidth * dpi.DpiScaleX, h = ActualHeight * dpi.DpiScaleY;
        double x = work.Right < bounds.Right ? work.Right - w : work.Left > bounds.Left ? work.Left : cursor.X - w / 2;
        // a hidden taskbar takes no space: then the half of the screen with the cursor decides
        bool top = work == bounds ? cursor.Y < bounds.Top + bounds.Height / 2 : work.Top > bounds.Top;
        double y = top ? work.Top : work.Bottom - h;
        Move(hwnd, (int)Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - w)), (int)Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - h)));
        Opacity = 1;
        Activate();
        SetForegroundWindow(hwnd);
    }

    static void Move(IntPtr hwnd, int x, int y) => SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010);   // NOSIZE, NOZORDER, NOACTIVATE

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
}
