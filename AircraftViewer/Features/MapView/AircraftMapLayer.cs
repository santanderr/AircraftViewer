using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Manipulations;
using Mapsui.Projections;
using AircraftViewer.Common;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.Mapsui;

namespace AircraftViewer.Features.MapView;

/// <summary>
/// Holds every tracked plane and draws them through <see cref="AircraftLayerRenderer"/>.
/// The planes are deliberately not Mapsui features: Mapsui draws those one at a
/// time, which is too slow for thousands of them.
/// </summary>
public sealed class AircraftMapLayer : BaseLayer
{
    private const double MaxScale = 0.75;
    private const double RegionalScale = 0.22;
    private const double MinScale = 0.07;

    private const double ReferenceResolution = 150.0;
    private const double ReferenceScale = 0.3;
    private const double RegionalResolution = ReferenceResolution * ReferenceScale / RegionalScale;

    // Planes are clickable within this many pixels even when their icon is tiny.
    private const double MinHitRadius = 12;

    /// <summary>Width of the square the icon SVGs are drawn on, at scale 1.</summary>
    public const float IconCanvasSize = 302;

    // Most silhouettes fill about half of that.
    private const double IconBodyRadius = IconCanvasSize / 4;

    private static readonly TimeSpan IconRefreshInterval = TimeSpan.FromMilliseconds(100);

    private readonly Dictionary<string, AircraftIcon> _icons = new();
    private readonly Channel<AircraftIcon> _iconsToLoad = Channel.CreateUnbounded<AircraftIcon>();
    private readonly CancellationTokenSource _disposed = new();

    // Replaced as a whole, because the render thread reads it while the UI thread updates it.
    private volatile Snapshot _current;

    internal Snapshot Current => _current;

    /// <summary>Drawn for unknown types, and for known ones while their icon loads.</summary>
    internal AircraftIcon FallbackIcon { get; }

    public AircraftMapLayer() : base(MapFactory.AircraftLayerName)
    {
        Style = null;
        CustomLayerRendererName = AircraftLayerRenderer.Register();
        FallbackIcon = GetIcon(typeCode: null);
        _current = new Snapshot([], [FallbackIcon], null);
        _ = Task.Run(LoadIconsAsync);
    }

    /// <summary>Replaces all planes on the map. Call from the UI thread.</summary>
    public void SetAircraft(IReadOnlyList<Aircraft> aircraft, AircraftTypeLookup typeLookup)
    {
        var planes = new Plane[aircraft.Count];
        for (var i = 0; i < planes.Length; i++)
        {
            var (x, y) = SphericalMercator.FromLonLat(aircraft[i].Longitude, aircraft[i].Latitude);
            planes[i] = new Plane(aircraft[i], x, y, GetIcon(typeLookup.GetTypeCode(aircraft[i].Icao)));
        }

        _current = new Snapshot(planes, _icons.Values.ToArray(), _current.SelectedIcao);
        DataHasChanged();
    }

    /// <summary>Highlights one plane, or none. Call from the UI thread.</summary>
    public void Select(string? icao)
    {
        _current = _current with { SelectedIcao = icao };
        DataHasChanged();
    }

    /// <summary>The plane closest to a click, or null if none is near it.</summary>
    public Aircraft? FindAt(ScreenPosition position, Viewport viewport)
    {
        var radius = Math.Max(MinHitRadius, IconBodyRadius * GetIconScale(viewport.Resolution));
        var closest = radius * radius;
        Aircraft? found = null;

        foreach (var plane in _current.Planes)
        {
            var (x, y) = viewport.WorldToScreenXY(plane.X, plane.Y);
            var distance = (x - position.X) * (x - position.X) + (y - position.Y) * (y - position.Y);
            if (distance > closest) continue;

            closest = distance;
            found = plane.Aircraft;
        }

        return found;
    }

    /// <summary>
    /// Icon size relative to its SVG. Icons grow in proportion when zooming in;
    /// zoomed out past regional level they shrink more slowly, so that a whole
    /// continent of planes neither overlaps completely nor disappears.
    /// </summary>
    public static double GetIconScale(double resolution)
    {
        var scale = resolution <= RegionalResolution
            ? ReferenceScale * ReferenceResolution / resolution
            : RegionalScale * Math.Cbrt(RegionalResolution / resolution);
        return 1.618 * Math.Clamp(scale, MinScale, MaxScale);
    }

    /// <summary>Always empty: see the class remarks.</summary>
    public override IEnumerable<IFeature> GetFeatures(MRect box, double resolution) => [];

    protected override void Dispose(bool disposing)
    {
        if (disposing) _disposed.Cancel();
        base.Dispose(disposing);
    }

    private AircraftIcon GetIcon(string? typeCode)
    {
        var path = AircraftIconProvider.GetIconPath(typeCode);
        if (_icons.TryGetValue(path, out var icon)) return icon;

        icon = new AircraftIcon(path);
        _icons.Add(path, icon);
        _iconsToLoad.Writer.TryWrite(icon);
        return icon;
    }

    private async Task LoadIconsAsync()
    {
        try
        {
            while (await _iconsToLoad.Reader.WaitToReadAsync(_disposed.Token))
            {
                var sinceRefresh = Stopwatch.StartNew();
                while (!_disposed.IsCancellationRequested && _iconsToLoad.Reader.TryRead(out var icon))
                {
                    icon.Load();
                    if (sinceRefresh.Elapsed < IconRefreshInterval) continue;

                    DataHasChanged();
                    sinceRefresh.Restart();
                }
                DataHasChanged();
            }
        }
        catch (OperationCanceledException)
        {
            // The layer was removed.
        }
    }

    /// <param name="X">Position in the map's projection, so drawing needs no trigonometry.</param>
    internal readonly record struct Plane(Aircraft Aircraft, double X, double Y, AircraftIcon Icon);

    internal sealed record Snapshot(Plane[] Planes, AircraftIcon[] Icons, string? SelectedIcao);
}
