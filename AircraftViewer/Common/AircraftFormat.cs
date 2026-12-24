using System;
using System.Globalization;

namespace AircraftViewer.Common;

/// <summary>
/// Display text for aircraft values. OpenSky reports meters and meters per
/// second; aviation uses feet and knots, so those come first in the UI.
/// </summary>
public static class AircraftFormat
{
    private const double FeetPerMeter = 3.28084;
    private const double KnotsPerMeterPerSecond = 1.943844;
    private const double KmhPerMeterPerSecond = 3.6;

    private static readonly string[] CompassPoints = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    /// <summary>The callsign, or the ICAO address for aircraft that don't send one.</summary>
    public static string Name(Aircraft aircraft) =>
        string.IsNullOrWhiteSpace(aircraft.Callsign) ? aircraft.Icao.ToUpperInvariant() : aircraft.Callsign;

    public static double ToFeet(double meters) => meters * FeetPerMeter;

    public static string Feet(double meters) => $"{ToFeet(meters):N0} ft";
    public static string Meters(double meters) => $"{meters:N0} m";
    public static string Knots(double metersPerSecond) => $"{metersPerSecond * KnotsPerMeterPerSecond:N0} kt";
    public static string Kmh(double metersPerSecond) => $"{metersPerSecond * KmhPerMeterPerSecond:N0} km/h";

    public static string Track(double degrees)
    {
        var whole = (int)Math.Round(degrees) % 360;
        return $"{whole:000}° {CompassPoints[(int)Math.Round(whole / 45.0) % 8]}";
    }

    // Invariant: a decimal comma would run into the comma between the two values.
    public static string Position(Aircraft aircraft) =>
        string.Create(CultureInfo.InvariantCulture, $"{aircraft.Latitude:0.0000}, {aircraft.Longitude:0.0000}");
}
