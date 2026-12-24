using Avalonia.Media;
using Mapsui;
using Color = Mapsui.Styles.Color;

namespace AircraftViewer.Common;

/// <summary>
/// Maps an aircraft's altitude (meters, as reported by OpenSky) to a fixed
/// altitude band color. Used both for the map's selected-aircraft highlight
/// and the FlightInfo card's altitude indicator, so thresholds/colors only
/// need to change in one place.
/// </summary>
public static class AltitudeColorMapper
{
    private const double GroundMaxMeters = 30;
    private const double LowMaxMeters = 3048;
    private const double MediumMaxMeters = 7620;
    private const double CruiseMaxMeters = 12192;

    private const string GroundHex = "#A1A1A1";
    private const string LowHex = "#E8C547";
    private const string MediumHex = "#56E8D0";
    private const string CruiseHex = "#ED470C";
    private const string HighHex = "#D90707";

    /// <summary>Upper limit (meters) and color of each band, lowest first. The last band is open-ended.</summary>
    public static readonly (double MaxMeters, IBrush Brush)[] Bands =
    [
        (GroundMaxMeters, GetAvaloniaBrush(GroundMaxMeters)),
        (LowMaxMeters, GetAvaloniaBrush(LowMaxMeters)),
        (MediumMaxMeters, GetAvaloniaBrush(MediumMaxMeters)),
        (CruiseMaxMeters, GetAvaloniaBrush(CruiseMaxMeters)),
        (double.PositiveInfinity, GetAvaloniaBrush(double.PositiveInfinity)),
    ];

    private static string GetHex(double altitudeMeters) => altitudeMeters switch
    {
        <= GroundMaxMeters => GroundHex,
        <= LowMaxMeters => LowHex,
        <= MediumMaxMeters => MediumHex,
        <= CruiseMaxMeters => CruiseHex,
        _ => HighHex,
    };
    

    /// <summary>For Mapsui's ImageStyle.Image.SvgFillColor.</summary>
    public static Color GetMapsuiColor(double altitudeMeters) => Color.FromString(GetHex(altitudeMeters));

    /// <summary>For Avalonia XAML bindings (e.g. an Ellipse swatch's Fill).</summary>
    public static IBrush GetAvaloniaBrush(double altitudeMeters) =>
        new SolidColorBrush(Avalonia.Media.Color.Parse(GetHex(altitudeMeters)));
}