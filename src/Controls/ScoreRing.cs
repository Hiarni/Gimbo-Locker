using System.Windows;
using System.Windows.Media;

namespace GimboLocker.Controls;

internal static class Paint
{
    public static Pen Pen(Brush b, double w)
    {
        var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze();
        return p;
    }
}

public sealed class ScoreRing : FrameworkElement
{
    public static readonly DependencyProperty FractionProperty = DependencyProperty.Register(nameof(Fraction), typeof(double), typeof(ScoreRing),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(ScoreRing),
        new FrameworkPropertyMetadata(14.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Follows the design and with it the colours read in <see cref="OnRender"/>.</summary>
    static readonly DependencyProperty FillProperty = DependencyProperty.Register("Fill", typeof(Brush), typeof(ScoreRing),
        new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

    public ScoreRing() => SetResourceReference(FillProperty, "RingGrad");

    /// <summary>Filled part, 0 … 1.</summary>
    public double Fraction
    {
        get => (double)GetValue(FractionProperty);
        set => SetValue(FractionProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    private const double Start = 135, Sweep = 270;

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        double t = Thickness;
        double r = (size - t) / 2 - 6;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        var track = Paint.Pen(new SolidColorBrush(Design.Color("Track")), t);
        dc.DrawGeometry(null, track, Arc(c, r, Start, Sweep));
        var tick = Paint.Pen(new SolidColorBrush(Design.Color("Tick")), 1.2);
        for (int i = 0; i <= 10 && size > 120; i++) // small rings: the ticks would cross in the middle
        {
            double a = (Start + Sweep * i / 10) * Math.PI / 180;
            var p1 = new Point(c.X + Math.Cos(a) * (r - t / 2 - 6), c.Y + Math.Sin(a) * (r - t / 2 - 6));
            var p2 = new Point(c.X + Math.Cos(a) * (r - t / 2 - (i % 5 == 0 ? 14 : 10)), c.Y + Math.Sin(a) * (r - t / 2 - (i % 5 == 0 ? 14 : 10)));
            dc.DrawLine(tick, p1, p2);
        }
        double f = Math.Clamp(Fraction, 0, 1);
        if (f <= 0.001) return;
        var brush = (Brush)GetValue(FillProperty);
        var arc = Arc(c, r, Start, Sweep * f);
        var glowBrush = brush.CloneCurrentValue();
        glowBrush.Opacity = 0.1;
        dc.DrawGeometry(null, Paint.Pen(glowBrush, t * 2.2), arc);
        dc.DrawGeometry(null, Paint.Pen(brush, t), arc);
        double ea = (Start + Sweep * f) * Math.PI / 180;
        var end = new Point(c.X + Math.Cos(ea) * r, c.Y + Math.Sin(ea) * r);
        dc.DrawEllipse(Brushes.White, null, end, t * 0.28, t * 0.28);
    }

    private static Geometry Arc(Point c, double r, double startDeg, double sweepDeg)
    {
        sweepDeg = Math.Min(sweepDeg, 359.99);
        double a0 = startDeg * Math.PI / 180, a1 = (startDeg + sweepDeg) * Math.PI / 180;
        var p0 = new Point(c.X + Math.Cos(a0) * r, c.Y + Math.Sin(a0) * r);
        var p1 = new Point(c.X + Math.Cos(a1) * r, c.Y + Math.Sin(a1) * r);
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(p0, false, false);
            ctx.ArcTo(p1, new Size(r, r), 0, sweepDeg > 180, SweepDirection.Clockwise, true, true);
        }
        g.Freeze();
        return g;
    }
}

/// <summary>Horizontal bar.</summary>
public sealed class Meter : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(Meter),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(Meter),
        new FrameworkPropertyMetadata(Brushes.SteelBlue, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>0 … 1.</summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        double r = h / 2;
        dc.DrawRoundedRectangle(new SolidColorBrush(Design.Color("MeterTrack")), null, new Rect(0, 0, w, h), r, r);
        double v = Math.Clamp(Value, 0, 1);
        if (v > 0) dc.DrawRoundedRectangle(Fill, null, new Rect(0, 0, Math.Max(h, w * v), h), r, r);
    }
}
