using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using AircraftViewer.Common;
using AircraftViewer.Infrastructure.OpenSky;
using Avalonia.Threading;

namespace AircraftViewer.Features.AircraftTracking.Services;

/// <summary>
/// Owns the live set of tracked aircraft. Subscribes to OpenSkyApiClient's raw
/// JSON stream, parses it, and exposes the current snapshot, which is replaced as
/// a whole on the UI thread whenever new data arrives.
/// </summary>
public sealed class AircraftPositionService
{
    private readonly OpenSkyApiClient _apiClient;

    public IReadOnlyList<Aircraft> Aircraft { get; private set; } = [];

    /// <summary>Raised on the UI thread whenever a new snapshot has been parsed and applied.</summary>
    public event Action? AircraftUpdated;

    public AircraftPositionService(OpenSkyApiClient apiClient)
    {
        _apiClient = apiClient;
        _apiClient.StatesReceived += OnStatesReceived;
    }

    public void Start() => _apiClient.Start();
    public void Stop() => _apiClient.Stop();

    /// <summary>Switches tracking to everything within the given bounds, in degrees.</summary>
    public void SetArea(double south, double west, double north, double east) =>
        _apiClient.SetArea(south, west, north, east);

    private void OnStatesReceived(string json)
    {
        var root = JsonNode.Parse(json);
        var states = root?["states"]?.AsArray();
        if (states is null)
            return;

        var updated = new List<Aircraft>();
        foreach (var state in states)
        {
            if (state is not JsonArray arr) continue;
            var ac = AircraftSentence.Parse(arr);
            if (ac is not null) updated.Add(ac);
        }

        Dispatcher.UIThread.Post(() =>
        {
            Aircraft = updated;
            AircraftUpdated?.Invoke();

        });

    }
}