using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace GimboLocker.Controls;

/// <summary>Button with an icon before its text; the look comes from the style of a normal button.</summary>
public sealed class IconButton : System.Windows.Controls.Button
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(nameof(Symbol), typeof(SymbolRegular), typeof(IconButton), new PropertyMetadata(SymbolRegular.Empty));
    public static readonly DependencyProperty FilledProperty = DependencyProperty.Register(nameof(Filled), typeof(bool), typeof(IconButton), new PropertyMetadata(false));
    public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(nameof(IconSize), typeof(double), typeof(IconButton), new PropertyMetadata(15.0));

    public IconButton() => SetResourceReference(ContentTemplateProperty, "IconText");

    public SymbolRegular Symbol { get => (SymbolRegular)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }
    public bool Filled { get => (bool)GetValue(FilledProperty); set => SetValue(FilledProperty, value); }
    public double IconSize { get => (double)GetValue(IconSizeProperty); set => SetValue(IconSizeProperty, value); }
}
