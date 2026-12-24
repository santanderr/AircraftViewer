using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AircraftViewer.Common;

namespace AircraftViewer.Features.FlightInfo;

/// <summary>
/// A vertical altitude scale with the aircraft marked on it. It is also the key
/// to the altitude colors: each band is drawn in the color the map and list use.
/// </summary>
public sealed class AltitudeScale : Control
{
    private const double TopMeters = 15240; // 50,000 ft
    private const double LabelWidth = 40;
    private const double BarWidth = 6;
    private const double BandGap = 2;
    private const double MarkerSize = 7;
    private const double LabelFontSize = 11;

    public static readonly StyledProperty<double> AltitudeProperty =
        AvaloniaProperty.Register<AltitudeScale, double>(nameof(Altitude));

    public static readonly StyledProperty<IBrush?> LabelBrushProperty =
        AvaloniaProperty.Register<AltitudeScale, IBrush?>(nameof(LabelBrush));

    public static readonly StyledProperty<IBrush?> MarkerBrushProperty =
        AvaloniaProperty.Register<AltitudeScale, IBrush?>(nameof(MarkerBrush));

    static AltitudeScale()
    {
        AffectsRender<AltitudeScale>(AltitudeProperty, LabelBrushProperty, MarkerBrushProperty);
    }

    /// <summary>Altitude in meters.</summary>
    public double Altitude
    {
        get => GetValue(AltitudeProperty);
        set => SetValue(AltitudeProperty, value);
    }

    public IBrush? LabelBrush
    {
        get => GetValue(LabelBrushProperty);
        set => SetValue(LabelBrushProperty, value);
    }

    public IBrush? MarkerBrush
    {
        get => GetValue(MarkerBrushProperty);
        set => SetValue(MarkerBrushProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(LabelWidth + BarWidth + MarkerSize + 4, 0);

    public override void Render(DrawingContext context)
    {
        // Half a label of room at each end, so the marker and labels aren't cut off.
        const double inset = LabelFontSize / 2 + 2;
        var height = Bounds.Height - 2 * inset;
        if (height <= 0) return;

        double YOf(double meters) => inset + height * (1 - Math.Clamp(meters / TopMeters, 0, 1));

        double lower = 0;
        foreach (var (maxMeters, brush) in AltitudeColorMapper.Bands)
        {
            var upper = Math.Min(maxMeters, TopMeters);
            var top = YOf(upper) + BandGap;
            var bottom = YOf(lower);

            // The ground band is a few meters tall: too thin to draw to scale.
            if (bottom - top > 1)
            {
                context.DrawRectangle(brush, null, new Rect(LabelWidth, top, BarWidth, bottom - top), 2, 2);
                DrawLabel(context, lower, bottom);
            }

            lower = upper;
        }

        DrawMarker(context, YOf(Altitude));
    }

    private void DrawLabel(DrawingContext context, double meters, double y)
    {
        // Band limits are whole thousands of feet, stored as rounded meters.
        var thousands = Math.Round(AircraftFormat.ToFeet(meters) / 1000);
        var text = new FormattedText(thousands == 0 ? "0 ft" : $"{thousands * 1000:N0}", CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, new Typeface(TextElementFontFamily), LabelFontSize, LabelBrush);
        context.DrawText(text, new Point(LabelWidth - 6 - text.Width, y - text.Height / 2));
    }

    private FontFamily TextElementFontFamily => GetValue(Avalonia.Controls.Documents.TextElement.FontFamilyProperty);

    private void DrawMarker(DrawingContext context, double y)
    {
        const double tip = LabelWidth + BarWidth + 2;
        var marker = new StreamGeometry();
        using (var g = marker.Open())
        {
            g.BeginFigure(new Point(tip, y), isFilled: true);
            g.LineTo(new Point(tip + MarkerSize, y - MarkerSize * 0.7));
            g.LineTo(new Point(tip + MarkerSize, y + MarkerSize * 0.7));
            g.EndFigure(isClosed: true);
        }
        context.DrawGeometry(MarkerBrush, null, marker);
    }
}
