using Avalonia.Controls;
using CommunityToolkit.Mvvm.Messaging;
using AircraftViewer.Common.Messages;
using AircraftViewer.Infrastructure.Mapsui;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Manipulations;
using Mapsui.Projections;
using Mapsui.UI.Avalonia;
namespace AircraftViewer.Features.MapView;

public partial class MapView : UserControl
{
    public MapView()
    {
        InitializeComponent();

        var mapControl = this.FindControl<MapControl>("Map");
        if (mapControl is not null)
        {
            mapControl.Info += OnMapInfo;
            mapControl.MapTapped += OnMapTapped;
        }
    }

    // Double-click: refetch aircraft around that point (the default area is only
    // a corner of the world). Single taps and long presses still go to OnMapInfo.
    private void OnMapTapped(object? sender, MapEventArgs e)
    {
        if (e.GestureType != GestureType.DoubleTap) return;
        if (DataContext is not MapViewModel viewModel) return;

        var (longitude, latitude) = SphericalMercator.ToLonLat(e.WorldPosition.X, e.WorldPosition.Y);
        viewModel.LoadAircraftAround(latitude, longitude);
    }

    private void OnMapInfo(object? sender, MapInfoEventArgs e)
    {
        if (sender is not MapControl mapControl) return;

        var mapInfo = e.GetMapInfo(mapControl.Map.Layers.FindLayer(MapFactory.AircraftLayerName));
        var feature = mapInfo?.Feature;
        if (feature is null) return;

        if (feature["icao"] is not string icao) return;

        if (DataContext is not MapViewModel viewModel) return;

        var aircraft = viewModel.FindAircraftByIcao(icao);
        if (aircraft is null) return;

        WeakReferenceMessenger.Default.Send(new AircraftSelectedMessage(aircraft));
    }
}