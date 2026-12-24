using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using AircraftViewer.Common;
using AircraftViewer.Infrastructure.OpenSky;
using Avalonia.Threading;

namespace AircraftViewer.Features.AircraftTracking.Services;

/// <summary>
/// Owns the live set of tracked aircraft. Subscribes to OpenSkyApiClient's raw
/// JSON stream, parses it, and exposes the current snapshot as an observable
/// collection for the UI thread to bind to.
/// </summary>
public sealed class AircraftPositionService
{
    private readonly OpenSkyApiClient _apiClient;

    public ObservableCollection<Aircraft> Aircraft { get; } = new();

    /// <summary>Raised on the thread pool whenever a new snapshot has been parsed and applied.</summary>
    public event Action? AircraftUpdated;

    /// <summary>Raised on the UI thread when a fetch starts, succeeds or fails.</summary>
    public event Action<FeedStatus>? StatusChanged;

    public AircraftPositionService(OpenSkyApiClient apiClient)
    {
        _apiClient = apiClient;
        _apiClient.StatesReceived += OnStatesReceived;
        _apiClient.StatusChanged += status => Dispatcher.UIThread.Post(() => StatusChanged?.Invoke(status));
    }

    public void Start() => _apiClient.Start();
    public void Stop() => _apiClient.Stop();
    public void Refresh() => _apiClient.Refresh();

    /// <summary>Switches tracking to everything within radiusKm of the given point.</summary>
    public void SetRadius(double latitude, double longitude, double radiusKm) =>
        _apiClient.SetRadius(latitude, longitude, radiusKm);

    private void OnStatesReceived(string json)
    {
        var root = JsonNode.Parse(json);
        // OpenSky sends "states": null for an area without aircraft. That is an
        // empty list, not a missing one: the previous area's aircraft must go.
        var states = root?["states"]?.AsArray() ?? [];

        var updated = new List<Aircraft>();
        foreach (var state in states)
        {
            if (state is not JsonArray arr) continue;
            var ac = AircraftSentence.Parse(arr);
            if (ac is not null) updated.Add(ac);
        }

        Dispatcher.UIThread.Post(() =>
        {
            Aircraft.Clear();
            foreach (var ac in updated)
                Aircraft.Add(ac);
            AircraftUpdated?.Invoke();

        });

    }
}