using Avalonia.Media;
using AircraftViewer.Common;

namespace AircraftViewer.Features.AircraftList;

/// <summary>One line in the sidebar list.</summary>
public sealed class AircraftRow(Aircraft aircraft, string? typeCode)
{
    public Aircraft Aircraft { get; } = aircraft;
    public string Name { get; } = AircraftFormat.Name(aircraft);
    public string Type { get; } = typeCode ?? "Unknown type";
    public string Altitude => AircraftFormat.Feet(Aircraft.Altitude);
    public string Speed => AircraftFormat.Knots(Aircraft.Speed);
    public IBrush AltitudeColor => AltitudeColorMapper.GetAvaloniaBrush(Aircraft.Altitude);

    /// <summary>What a screen reader says for the row.</summary>
    public string Description => $"{Name}, {Type}, {Altitude}, {Speed}";

    public bool Matches(string search) =>
        Name.Contains(search, System.StringComparison.OrdinalIgnoreCase)
        || Aircraft.Icao.Contains(search, System.StringComparison.OrdinalIgnoreCase)
        || Type.Contains(search, System.StringComparison.OrdinalIgnoreCase);
}
