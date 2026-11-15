using System;
using System.Linq;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using AircraftViewer.Common;
using AircraftViewer.Features.AircraftTracking.Services;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.Mapsui;
using AircraftViewer.ViewModels;
using Avalonia.Threading;

namespace AircraftViewer.Features.MapView;

public partial class MapViewModel : ViewModelBase
{
    // How far around a double-clicked point aircraft are fetched from OpenSky.
    // 200 km keeps the bbox under OpenSky's 25 sq° tier, i.e. 1 credit per fetch.
    private const double FetchRadiusKm = 200;

    private readonly AircraftPositionService _positionService;
    private readonly AircraftTypeLookup _typeLookup;

    private string? _selectedIcao;
    private Timer? _debounceTimer;

    [ObservableProperty]
    private Mapsui.Map _map;

    public MapViewModel(AircraftPositionService positionService, AircraftTypeLookup typeLookup)
    {
        _positionService = positionService;
        _typeLookup = typeLookup;

        _map = MapFactory.Create();

        _positionService.AircraftUpdated += OnAircraftUpdated;
        _map.Navigator.ViewportChanged += OnViewportChanged;
    }

    public Aircraft? FindAircraftByIcao(string icao) =>
        _positionService.Aircraft.FirstOrDefault(a => a.Icao == icao);

    public void LoadAircraftAround(double latitude, double longitude) =>
        _positionService.SetRadius(latitude, longitude, FetchRadiusKm);

    public void SelectAircraft(string icao)
    {
        _selectedIcao = icao;
        RebuildLayer();
    }

    private void OnAircraftUpdated() => RebuildLayer();

    private void OnViewportChanged(object? sender, EventArgs e)
    {
        // Debounce: zoom/pan fires this continuously during a gesture.
        // Only rebuild once movement has settled for 150ms, so we don't
        // rebuild the whole layer dozens of times per second mid-zoom.
        _debounceTimer?.Dispose();
        _debounceTimer = new Timer(_ =>
        {
            Dispatcher.UIThread.Post(RebuildLayer);
        }, null, dueTime: 150, period: Timeout.Infinite);
    }

    private void RebuildLayer()
    {
        var resolution = Map.Navigator.Viewport.Resolution;
        var newLayer = AircraftMapLayer.Build(_positionService.Aircraft, _typeLookup, _selectedIcao, resolution);

        var existing = Map.Layers.FindLayer(MapFactory.AircraftLayerName).FirstOrDefault();
        if (existing is not null)
            Map.Layers.Remove(existing);

        Map.Layers.Add(newLayer);
        Map.RefreshData();
    }
}