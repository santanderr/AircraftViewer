using System;
using System.Linq;
using System.Threading;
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
using Avalonia.Threading;

namespace AircraftViewer.Features.MapView;

public partial class MapViewModel : ViewModelBase, IRecipient<AircraftSelectedMessage>
{
    // How far around a double-clicked point aircraft are fetched from OpenSky.
    // 200 km keeps the bbox under OpenSky's 25 sq° tier, i.e. 1 credit per fetch.
    private const double FetchRadiusKm = 200;

    private const long AnimationMs = 200;

    // Map area behind the sidebar, the flight card and the top row of buttons.
    private const double CoveredLeft = 320;
    private const double CoveredRight = 360;
    private const double CoveredTop = 72;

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

        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public Aircraft? FindAircraftByIcao(string icao) =>
        _positionService.Aircraft.FirstOrDefault(a => a.Icao == icao);

    public void LoadAircraftAround(double latitude, double longitude) =>
        _positionService.SetRadius(latitude, longitude, FetchRadiusKm);

    public void Receive(AircraftSelectedMessage message)
    {
        SelectAircraft(message.Value?.Icao);
        if (message.Value is { } aircraft) BringIntoView(aircraft);
    }

    [RelayCommand]
    private void ZoomIn() => Map.Navigator.ZoomIn(AnimationMs);

    [RelayCommand]
    private void ZoomOut() => Map.Navigator.ZoomOut(AnimationMs);

    /// <summary>Same as double-clicking the middle of the map.</summary>
    [RelayCommand]
    private void LoadThisArea()
    {
        var viewport = Map.Navigator.Viewport;
        var (longitude, latitude) = SphericalMercator.ToLonLat(viewport.CenterX, viewport.CenterY);
        LoadAircraftAround(latitude, longitude);
    }

    private void SelectAircraft(string? icao)
    {
        _selectedIcao = icao;
        RebuildLayer();
        UpdateSelectionRing();
    }

    private void OnAircraftUpdated()
    {
        RebuildLayer();
        UpdateSelectionRing();
    }

    private void UpdateSelectionRing()
    {
        var selected = _selectedIcao is null ? null : FindAircraftByIcao(_selectedIcao);
        SelectionRingLayer.Update(Map, selected);
    }

    // The sidebar and the flight card cover the map's edges. If the aircraft would sit
    // under one of them, move it to the middle of the uncovered part; otherwise leave
    // the map where it is.
    private void BringIntoView(Aircraft aircraft)
    {
        var viewport = Map.Navigator.Viewport;
        var position = SphericalMercator.FromLonLat(aircraft.Longitude, aircraft.Latitude).ToMPoint();
        var screen = viewport.WorldToScreen(position);

        // The window closes the sidebar when it is narrow.
        var left = viewport.Width < MainWindow.CompactWidth ? 0 : CoveredLeft;
        var right = viewport.Width - CoveredRight;

        var isClear = screen.X > left && screen.X < right
                      && screen.Y > CoveredTop && screen.Y < viewport.Height - CoveredTop;
        if (isClear) return;

        var offset = (viewport.Width / 2 - (left + right) / 2) * viewport.Resolution;
        Map.Navigator.CenterOn(position.X + offset, position.Y, AnimationMs);
    }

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