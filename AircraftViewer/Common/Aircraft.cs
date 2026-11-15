using System;

namespace AircraftViewer.Common;

public sealed record Aircraft(
    string Icao,
    string Callsign,
    DateTime PosTime,
    Coordinates Coordinates,
    double Speed,
    double Altitude,
    double Trak)
{
    public double Latitude => Coordinates.Latitude;
    public double Longitude => Coordinates.Longitude;

    public override string ToString() => $"Aircraft [icao={Icao}, callsign={Callsign}, posTime={PosTime}, coordinate={Coordinates}, speed={Speed}, altitude={Altitude}, trak={Trak}]";
}
