using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace GimboLocker.Controls;

/// <summary>
/// Box with setting rows. Watches their visibility: the first visible row gets no line above (<see cref="IsFirstRowProperty"/>),
/// without a visible row the frame disappears (<see cref="HasRows"/>).
/// </summary>
public sealed class SettingGroup : ItemsControl
{
    /// <summary>First visible row of its box.</summary>
    public static readonly DependencyProperty IsFirstRowProperty =
        DependencyProperty.RegisterAttached("IsFirstRow", typeof(bool), typeof(SettingGroup), new PropertyMetadata(false));

    public static bool GetIsFirstRow(DependencyObject o) => (bool)o.GetValue(IsFirstRowProperty);
    public static void SetIsFirstRow(DependencyObject o, bool value) => o.SetValue(IsFirstRowProperty, value);

    public static readonly DependencyProperty HasRowsProperty =
        DependencyProperty.Register(nameof(HasRows), typeof(bool), typeof(SettingGroup), new PropertyMetadata(true));

    /// <summary>At least one row is visible.</summary>
    public bool HasRows
    {
        get => (bool)GetValue(HasRowsProperty);
        private set => SetValue(HasRowsProperty, value);
    }

    private static readonly DependencyPropertyDescriptor VisibilityDescriptor =
        DependencyPropertyDescriptor.FromProperty(VisibilityProperty, typeof(UIElement));

    private readonly List<SettingCard> _rows = [];
    private readonly List<UIElement> _watched = [];
    private bool _pending;

    public SettingGroup()
    {
        Loaded += (_, _) => Watch();
        Unloaded += (_, _) => Unwatch();
    }

    /// <summary>Watches all rows and the elements between them and the group (their visibility counts too).</summary>
    private void Watch()
    {
        Unwatch();
        foreach (var item in Items)
            if (item is DependencyObject d) Collect(d);
        foreach (var e in _watched) VisibilityDescriptor.AddValueChanged(e, OnVisibilityChanged);
        Update();
    }

    private void Unwatch()
    {
        foreach (var e in _watched) VisibilityDescriptor.RemoveValueChanged(e, OnVisibilityChanged);
        _watched.Clear();
        _rows.Clear();
    }

    private void Collect(DependencyObject d)
    {
        if (d is UIElement u && !_watched.Contains(u)) _watched.Add(u);
        if (d is SettingCard card)
        {
            _rows.Add(card);
            return; // the content of a row is not part of the structure
        }
        foreach (var child in LogicalTreeHelper.GetChildren(d))
            if (child is DependencyObject c) Collect(c);
    }

    private void OnVisibilityChanged(object? sender, EventArgs e)
    {
        if (_pending) return;
        _pending = true;
        Dispatcher.BeginInvoke(() => { _pending = false; Update(); }, DispatcherPriority.Render);
    }

    private void Update()
    {
        bool first = true;
        foreach (var row in _rows)
        {
            bool visible = ShownInGroup(row);
            SetIsFirstRow(row, visible && first);
            if (visible) first = false;
        }
        HasRows = !first;
    }

    /// <summary>The row and every element up to the group are shown.</summary>
    private bool ShownInGroup(FrameworkElement row)
    {
        for (DependencyObject? d = row; d != null && d != this; d = LogicalTreeHelper.GetParent(d))
            if (d is UIElement { Visibility: not Visibility.Visible }) return false;
        return true;
    }
}
