using System.Linq;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Styles;
using AircraftViewer.Common;

namespace AircraftViewer.Features.MapView;

/// <summary>
/// A ring under the selected aircraft. The altitude tint alone can match the
/// default aircraft color, so it isn't enough to find the selection.
/// </summary>
public static class SelectionRingLayer
{
    private const string LayerName = "Selection";
    private const double RingScale = 2; // of Mapsui's 32 px default symbol

    public static void Update(Map map, Aircraft? selected)
    {
        if (map.Layers.FindLayer(LayerName).FirstOrDefault() is not MemoryLayer layer)
        {
            layer = new MemoryLayer { Name = LayerName, Style = null };
            map.Layers.Insert(1, layer); // above the base map, below the aircraft
        }

        layer.Features = selected is null ? [] : [CreateRing(selected)];
        layer.DataHasChanged();
    }

    private static PointFeature CreateRing(Aircraft aircraft)
    {
        var position = SphericalMercator.FromLonLat(aircraft.Longitude, aircraft.Latitude).ToMPoint();
        var ring = new PointFeature(position);
        ring.Styles.Add(new SymbolStyle
        {
            SymbolType = SymbolType.Ellipse,
            SymbolScale = RingScale,
            Fill = new Brush(new Color(0, 0, 0, 90)),
            Outline = new Pen(Color.White, 1.5),
        });
        return ring;
    }
}
