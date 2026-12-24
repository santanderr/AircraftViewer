using System;
using System.Linq;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Styles.Thematics;
using AircraftViewer.Common;

namespace AircraftViewer.Features.MapView;

/// <summary>
/// A ring under the selected aircraft. The altitude tint alone can match the
/// default aircraft color, so it isn't enough to find the selection.
/// </summary>
public static class SelectionRingLayer
{
    private const string LayerName = "Selection";
    private const double MinDiameter = 28;

    public static void Update(Map map, Aircraft? selected)
    {
        if (map.Layers.FindLayer(LayerName).FirstOrDefault() is not MemoryLayer layer)
        {
            layer = new MemoryLayer { Name = LayerName, Style = new ThemeStyle(CreateRingStyle) };
            map.Layers.Insert(1, layer); // above the base map, below the aircraft
        }

        layer.Features = selected is null ? [] : [CreateFeature(selected)];
        layer.DataHasChanged();
    }

    private static PointFeature CreateFeature(Aircraft aircraft) =>
        new(SphericalMercator.FromLonLat(aircraft.Longitude, aircraft.Latitude).ToMPoint());

    // Asked for on every frame, so the ring keeps fitting the icon while zooming.
    private static IStyle CreateRingStyle(IFeature feature, Viewport viewport)
    {
        var iconSize = AircraftMapLayer.IconCanvasSize * AircraftMapLayer.GetIconScale(viewport.Resolution);
        return new SymbolStyle
        {
            SymbolType = SymbolType.Ellipse,
            SymbolScale = Math.Max(iconSize, MinDiameter) / SymbolStyle.DefaultWidth,
            Fill = new Brush(new Color(0, 0, 0, 90)),
            Outline = new Pen(Color.White, 1.5),
        };
    }
}
