using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mapsui.Extensions;
using Mapsui.Projections;
using AircraftViewer.Common;
using AircraftViewer.Common.Messages;
using AircraftViewer.Features.AircraftTracking.Services;
using AircraftViewer.Features.MainShell;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.Mapsui;
using AircraftViewer.ViewModels;
using Mapsui.Extensions;
using Mapsui.Manipulations;
using Mapsui.Projections;

namespace AircraftViewer.Features.MapView;

public partial class MapViewModel : ViewModelBase, IRecipient<AircraftSelectedMessage>
{
    // A double-click loads at least this far around the clicked point. On its own,
    // 200 km stays under OpenSky's 25 sq° tier, i.e. 1 credit per fetch; a larger
    // view costs up to 4, which at one fetch per 90 s still fits the 4000 a day
    // of a standard account.
    private const double MinFetchRadiusKm = 200;
    private const double KmPerDegree = 111.32;

    // Web Mercator ends here, and the map with it.
    private const double MaxLatitude = 85.05;

    private const long AnimationMs = 200;

    // Map area behind the sidebar, the flight card and the top row of buttons.
    private const double CoveredLeft = 320;
    private const double CoveredRight = 360;
    private const double CoveredTop = 72;

    private readonly AircraftPositionService _positionService;
    private readonly AircraftTypeLookup _typeLookup;
    private readonly AircraftMapLayer _aircraftLayer;

    [ObservableProperty]
    private Mapsui.Map _map;

    public MapViewModel(AircraftPositionService positionService, AircraftTypeLookup typeLookup)
    {
        _positionService = positionService;
        _typeLookup = typeLookup;

        _map = MapFactory.Create();
        _aircraftLayer = _map.Layers.OfType<AircraftMapLayer>().Single();

        _positionService.AircraftUpdated += OnAircraftUpdated;
    }

    public Aircraft? FindAircraftByIcao(string icao) =>
        _positionService.Aircraft.FirstOrDefault(a => a.Icao == icao);

    public Aircraft? FindAircraftAt(ScreenPosition position) =>
        _aircraftLayer.FindAt(position, Map.Navigator.Viewport);

    /// <summary>
    /// Loads everything in the current view, and at least
    /// <see cref="MinFetchRadiusKm"/> around the given point.
    /// </summary>
    public void LoadAircraftAround(double latitude, double longitude)
    {
        var deltaLat = MinFetchRadiusKm / KmPerDegree;
        var deltaLon = MinFetchRadiusKm / (KmPerDegree * Math.Cos(latitude * Math.PI / 180));

        var (south, north) = (latitude - deltaLat, latitude + deltaLat);
        var (west, east) = (longitude - deltaLon, longitude + deltaLon);

        if (Map.Navigator.Viewport.ToExtent() is { } view)
        {
            var (viewWest, viewSouth) = SphericalMercator.ToLonLat(view.MinX, view.MinY);
            var (viewEast, viewNorth) = SphericalMercator.ToLonLat(view.MaxX, view.MaxY);
            (south, north) = (Math.Min(south, viewSouth), Math.Max(north, viewNorth));
            (west, east) = (Math.Min(west, viewWest), Math.Max(east, viewEast));
        }

        _positionService.SetArea(
            Math.Clamp(south, -MaxLatitude, MaxLatitude), Math.Clamp(west, -180, 180),
            Math.Clamp(north, -MaxLatitude, MaxLatitude), Math.Clamp(east, -180, 180));
    }

    public void SelectAircraft(string icao) => _aircraftLayer.Select(icao);

    private void OnAircraftUpdated() => _aircraftLayer.SetAircraft(_positionService.Aircraft, _typeLookup);
}
