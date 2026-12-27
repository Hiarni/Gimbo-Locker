using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace GimboLocker;

public sealed class BoolVisConverter : IValueConverter
{
    public bool Invert { get; set; }
    public object Convert(object? value, Type t, object p, CultureInfo c) =>
        value switch { bool b => b, string s => s.Length > 0, ICollection l => l.Count > 0, null => false, _ => true } != Invert ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

public sealed class NotConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value is not true;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => value is not true;
}

/// <summary>Radio buttons: checked when the value equals the parameter. Only the checked one writes back, otherwise two windows switch each other for ever.</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value?.ToString() == p?.ToString();
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => value is not true ? Binding.DoNothing : t == typeof(bool) ? bool.Parse((string)p) : p;
}

public sealed class EqualsVisConverter : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value?.ToString() == p?.ToString() ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

public sealed class ToneConverter : IValueConverter
{
    /// <summary>Faint, as a background.</summary>
    public bool Fill { get; set; }

    public static SolidColorBrush Brush(Tone tone) => (SolidColorBrush)Application.Current.FindResource(tone switch { Tone.Ok => "OkBrush", Tone.Warn => "WarnBrush", Tone.Error => "ErrBrush", _ => "Text3" });

    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var brush = Brush(value is Tone tone ? tone : Tone.Neutral);
        return Fill ? new SolidColorBrush(Color.FromArgb(0x1C, brush.Color.R, brush.Color.G, brush.Color.B)) : brush;
    }

    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}
