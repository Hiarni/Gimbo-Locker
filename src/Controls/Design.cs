using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Wpf.Ui.Appearance;
using Wpf.Ui.Markup;

namespace GimboLocker.Controls;

/// <summary>Colour tables: dark, light and "Warm", a second light one in linen and brown (the same colours as Gimbo Backup).</summary>
public enum Look { Dark, Light, Warm }

/// <summary><see cref="Apply"/> puts the colours over WPF-UI as one dictionary; everything that reads them with DynamicResource follows at once.</summary>
public static class Design
{
    // name, dark, light, warm
    static readonly (string Key, string Dark, string Light, string Warm)[] Table =
    [
        ("Bg0", "#07080C", "#E8EBF0", "#F5ECDF"),
        ("Bg1", "#0C0E14", "#F1F3F7", "#FAF3E9"),
        ("Bg2", "#12151E", "#FCFDFE", "#FFFCF6"),
        ("Bg3", "#1A1E2A", "#EDF0F5", "#F7EEE1"),
        ("Row", "#08FFFFFF", "#F1F3F7", "#FAF3E9"),
        ("Stroke", "#1F2433", "#D3D9E3", "#E8D9C3"),
        ("Stroke2", "#2C3346", "#BFC7D5", "#D6C2A5"),
        ("Text1", "#F2F4F8", "#12161F", "#2C2219"),
        ("Text2", "#AEB5C6", "#414A5C", "#5A4A3A"),
        ("Text3", "#717A92", "#5B6478", "#6F5D4A"),
        ("TextOff", "#5A6275", "#8F97A6", "#A3978A"),
        ("GoFill", "#E4E8F0", "#1C2232", "#4A3020"),
        ("GoText", "#111520", "#F5F7FB", "#FFF9F1"),
        ("Shine", "#59FFFFFF", "#24FFFFFF", "#24FFFFFF"),
        ("SelectFill", "#2A3142", "#D9DFEA", "#F0DFC6"),
        ("SelectStroke", "#6B7690", "#6B7690", "#A98A64"),
        ("Accent", "#8E99B0", "#77829A", "#A67B4D"),
        ("AccentHi", "#D5DAE4", "#2A3142", "#5A3820"),
        ("Track", "#26FFFFFF", "#2112161F", "#212A231C"),
        ("MeterTrack", "#1CFFFFFF", "#2112161F", "#212A231C"),
        ("Tick", "#30FFFFFF", "#4012161F", "#402A231C"),
        ("Hover", "#10FFFFFF", "#0D12161F", "#0D2A231C"),
        ("NavHover", "#0DFFFFFF", "#0D12161F", "#0D2A231C"),
        ("MenuHover", "#16FFFFFF", "#1412161F", "#142A231C"),
        ("NavSel", "#14FFFFFF", "#1412161F", "#142A231C"),
        ("CaptionHover", "#1FFFFFFF", "#1412161F", "#142A231C"),
        ("ChipFill", "#14FFFFFF", "#0D12161F", "#0D2A231C"),
        ("ChipStroke", "#22FFFFFF", "#1F12161F", "#1F2A231C"),
        ("HoverFill", "#232A3A", "#E3E8F0", "#F1E4D0"),
        ("HoverStroke", "#46506A", "#98A2B6", "#BFA480"),
        ("StopFill", "#3A1A20", "#FBE6E8", "#FBE5E0"),
        ("StopStroke", "#6B2A33", "#E3A9AF", "#E5AEA3"),
        ("StopText", "#FFD6D9", "#8E1F2B", "#8C2A1E"),
        ("Thumb", "#33FFFFFF", "#4012161F", "#402A231C"),
        ("ThumbHover", "#55FFFFFF", "#6612161F", "#662A231C"),
        ("ThumbDrag", "#77FFFFFF", "#8012161F", "#802A231C"),
        ("Dots", "#0FFFFFFF", "#1212161F", "#122A231C"),
        ("News", "#F59E0B", "#855600", "#855600"),
        ("OkBrush", "#3DD68C", "#116C3C", "#116C3C"),
        ("WarnBrush", "#F5B83D", "#7D5100", "#7D5100"),
        ("ErrBrush", "#F0525F", "#B52937", "#B52937"),
    ];

    // colour: names the templates of WPF-UI read (toggle switch, combo box, text box, expander); the dark ones of WPF-UI stay
    const string Map = """
        Bg0: ApplicationBackgroundBrush WindowBackground SolidBackgroundFillColorBaseBrush
        Bg1: CardBackgroundFillColorSecondaryBrush ExpanderContentBackground TextOnAccentFillColorPrimaryBrush ToggleSwitchKnobFillOn ToggleSwitchKnobFillOnPointerOver ToggleSwitchKnobFillOnPressed
        Bg2: CardBackgroundFillColorDefaultBrush ExpanderHeaderBackground ComboBoxDropDownBackground FlyoutBackground
        Bg3: ControlFillColorDefaultBrush ControlFillColorInputActiveBrush TextControlBackground TextControlBackgroundFocused TextControlBackgroundDisabled ComboBoxBackground ComboBoxBackgroundFocused ComboBoxBackgroundDisabled ControlSolidFillColorDefaultBrush
        HoverFill: ControlFillColorSecondaryBrush TextControlBackgroundPointerOver ComboBoxBackgroundPointerOver
        Stroke: CardStrokeColorDefaultBrush CardStrokeColorDefaultSolidBrush DividerStrokeColorDefaultBrush ExpanderHeaderBorderBrush ExpanderHeaderBorderPointerOverBrush ExpanderHeaderDisabledBorderBrush
        Stroke2: ControlStrokeColorDefaultBrush ControlStrokeColorSecondaryBrush ControlElevationBorderBrush TextControlElevationBorderBrush TextControlBorderBrushDisabled ComboBoxBorderBrushDisabled ComboBoxDropDownBorderBrush FlyoutBorderBrush SurfaceStrokeColorFlyoutBrush
        Text1: TextFillColorPrimaryBrush TextControlForeground ComboBoxForeground ComboBoxItemForeground ComboBoxItemForegroundSelected ToggleSwitchContentForeground ExpanderHeaderForeground WindowForeground
        Text2: TextFillColorSecondaryBrush ComboBoxDropDownGlyphForeground TextControlButtonForeground ToggleSwitchKnobFillOff ToggleSwitchKnobFillOffPointerOver ToggleSwitchKnobFillOffPressed
        Text3: TextFillColorTertiaryBrush TextControlPlaceholderForeground TextPlaceholderColorBrush ControlStrongStrokeColorDefaultBrush ControlStrongFillColorDefaultBrush ToggleSwitchStrokeOff ToggleSwitchStrokeOffPointerOver ToggleSwitchStrokeOffPressed
        TextOff: TextFillColorDisabledBrush TextControlForegroundDisabled ComboBoxForegroundDisabled ToggleSwitchContentForegroundDisabled ToggleSwitchKnobFillOffDisabled ToggleSwitchStrokeOffDisabled ExpanderHeaderDisabledForeground ControlStrongStrokeColorDisabledBrush
        Accent: AccentFillColorDefaultBrush AccentFillColorSecondaryBrush AccentFillColorTertiaryBrush ToggleSwitchFillOn ToggleSwitchFillOnPointerOver ToggleSwitchFillOnPressed ToggleSwitchStrokeOn ToggleSwitchStrokeOnPointerOver ToggleSwitchStrokeOnPressed ComboBoxItemPillFillBrush TextControlFocusedBorderBrush ComboBoxBorderBrushFocused AccentFillColorSelectedTextBackgroundBrush
        AccentHi: AccentTextFillColorPrimaryBrush AccentTextFillColorSecondaryBrush AccentTextFillColorTertiaryBrush FocusStrokeColorOuterBrush KeyboardFocusBorderColorBrush
        SelectStroke: ToggleSwitchFillOnDisabled ToggleSwitchStrokeOnDisabled AccentFillColorDisabledBrush
        SelectFill: ComboBoxItemBackgroundSelected
        Hover: SubtleFillColorSecondaryBrush SubtleFillColorTertiaryBrush ToggleSwitchFillOffPointerOver ToggleSwitchFillOffPressed
        """;

    static ResourceDictionary? current;
    static readonly Dictionary<Tone, (SolidColorBrush Full, SolidColorBrush Faint)> tones = Enum.GetValues<Tone>().ToDictionary(t => t, _ => (new SolidColorBrush(), new SolidColorBrush()));

    public static Look Look { get; private set; }

    public static Color Color(string key)
    {
        var c = Table.First(c => c.Key == key);
        return Parse(Look switch { Look.Light => c.Light, Look.Warm => c.Warm, _ => c.Dark });
    }

    /// <summary>Always the same object with a changing colour: a converter is not asked again after a change of the design.</summary>
    public static SolidColorBrush Brush(Tone tone, bool faint = false) => faint ? tones[tone].Faint : tones[tone].Full;

    public static void Apply(Look look)
    {
        if (current is not null && look == Look) return;
        Look = look;
        var app = Application.Current.Resources;
        var theme = look == Look.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
        app.MergedDictionaries.OfType<ThemesDictionary>().First().Theme = theme;
        ApplicationAccentColorManager.Apply(Color("Accent"), theme);
        foreach (var (tone, (full, faint)) in tones)
        {
            var c = Color(tone switch { Tone.Ok => "OkBrush", Tone.Warn => "WarnBrush", Tone.Error => "ErrBrush", _ => "Text3" });
            (full.Color, faint.Color) = (c, System.Windows.Media.Color.FromArgb(0x1C, c.R, c.G, c.B));
        }
        var next = Build(look);
        if (current is not null) app.MergedDictionaries.Remove(current);
        app.MergedDictionaries.Add(current = next);
        // the accent manager writes these beside the dictionaries, where they would win
        foreach (var key in app.Keys.OfType<string>().Intersect(next.Keys.OfType<string>()).ToList()) app[key] = next[key];
    }

    static ResourceDictionary Build(Look look)
    {
        var d = new ResourceDictionary();
        foreach (var c in Table) d[c.Key] = new SolidColorBrush(Color(c.Key));
        if (look != Look.Dark)
            foreach (var line in Map.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                int at = line.IndexOf(':');
                foreach (var key in line[(at + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)) d[key] = d[line[..at]];
            }
        d["AccentGrad"] = new LinearGradientBrush(Color("Accent"), Color("AccentHi"), new Point(0, 0), new Point(1, 0));
        d["RingGrad"] = new LinearGradientBrush(Color("Accent"), Color("AccentHi"), new Point(0, 1), new Point(1, 0));
        d["DotGrid"] = new DrawingBrush(new GeometryDrawing((Brush)d["Dots"], null, new RectangleGeometry(new Rect(0, 0, 1.2, 1.2))))
        {
            TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 24, 24), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None,
        };
        (d["Glow1"], d["Glow2"], d["RingGlow"]) = look switch
        {
            Look.Light => (Glow(0.10, "#4F8BEF"), Glow(0.10, "#19B3C4"), Glow(0.16, "#4F8BEF")),
            Look.Warm => (Glow(0.22, "#F3A552"), Glow(0.12, "#E88C7A"), Glow(0.22, "#F3A552")),
            _ => (Glow(0.22, "#7C4DDB", "#204F8BEF"), Glow(0.12, "#19B3C4"), Glow(0.35, "#4F8BEF")),
        };
        bool dark = look == Look.Dark;
        d["ShadowTip"] = Shadow(14, 2, dark ? 0.5 : 0.18);
        d["ShadowMenu"] = Shadow(18, 3, dark ? 0.55 : 0.22);
        d["ShadowCard"] = Shadow(22, 4, dark ? 0.6 : 0.24);
        d["ShadowNotice"] = Shadow(24, 0, dark ? 0.5 : 0.22);
        d["ShadowDialog"] = Shadow(30, 0, dark ? 0.6 : 0.28);
        return d;
    }

    static RadialGradientBrush Glow(double opacity, string from, string? middle = null)
    {
        var end = Parse(middle ?? from);
        end.A = 0;
        var b = new RadialGradientBrush(Parse(from), end) { Opacity = opacity };
        if (middle is not null) b.GradientStops.Insert(1, new GradientStop(Parse(middle), 0.55));
        return b;
    }

    static DropShadowEffect Shadow(double blur, double depth, double opacity) => new() { BlurRadius = blur, ShadowDepth = depth, Opacity = opacity };

    static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}
