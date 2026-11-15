using AircraftViewer.Features.MapView;
using global::Mapsui;
using Mapsui.Extensions;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling;

namespace AircraftViewer.Infrastructure.Mapsui;

public static class MapFactory
{
    public const string AircraftLayerName = "Aircraft";

    private static readonly Color MapBackground = Color.FromString("#212529"); // same as App.axaml BackgroundColor
    private const double TileOpacity = 0.4;

    public static Map Create()
    {
        var map = new Map
        {
            // Keeps the map and the "no tiles loaded yet" area in the app's dark tone.
            BackColor = MapBackground,
        };

        var baseLayer = OpenStreetMap.CreateTileLayer();
        baseLayer.Opacity = TileOpacity; // OSM tiles are bright; dim them for the dark UI.
        map.Layers.Add(baseLayer);
        map.Layers.Add(AircraftMapLayer.CreateEmpty());

        // Startup view: Hamburg, roughly the 200 km area the API fetches.
        var center = SphericalMercator.FromLonLat(9.9937, 53.5511).ToMPoint();
        map.Navigator.CenterOnAndZoomTo(center, 300);

        return map;
    }
}
