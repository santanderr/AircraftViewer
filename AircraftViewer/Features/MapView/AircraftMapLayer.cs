using System;
using System.Collections.Generic;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Styles;
using AircraftViewer.Common;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.Mapsui;

namespace AircraftViewer.Features.MapView;

public static class AircraftMapLayer
{
    private static readonly Color DefaultFillColor = Color.FromString("#E8C547");

    private const double MinScale = 0.22;
    private const double MaxScale = 0.75;


    private const double ReferenceResolution = 150.0;
    private const double ReferenceScale = 0.3;

    public static ILayer CreateEmpty() => Build([], typeLookup: null, selectedIcao: null, resolution: ReferenceResolution);

    public static ILayer Build(
        IEnumerable<Aircraft> aircraftList,
        AircraftTypeLookup? typeLookup,
        string? selectedIcao,
        double resolution)
    {
        var scale = ComputeClampedScale(resolution);
        var features = new List<IFeature>();

        foreach (var aircraft in aircraftList)
        {
            var point = SphericalMercator
                .FromLonLat(aircraft.Longitude, aircraft.Latitude)
                .ToMPoint();

            var feature = new PointFeature(point);
            feature["icao"] = aircraft.Icao;

            var typeCode = typeLookup?.GetTypeCode(aircraft.Icao);
            var iconPath = AircraftIconProvider.GetIconPath(typeCode);

            var isSelected = selectedIcao is not null && aircraft.Icao == selectedIcao;
            var fillColor = isSelected
                ? AltitudeColorMapper.GetMapsuiColor(aircraft.Altitude)
                : DefaultFillColor;

            feature.Styles.Add(new ImageStyle
            {
                Image = new Image
                {
                    Source = iconPath,
                    SvgFillColor = fillColor,
                },
                SymbolScale = scale,
                SymbolRotation = aircraft.Trak,
                RotateWithMap = true,
            });

            features.Add(feature);
        }

        return new MemoryLayer
        {
            Name = MapFactory.AircraftLayerName,
            Features = features,
            Style = null,
        };
    }

    private static double ComputeClampedScale(double resolution)
    {
        // Scale grows as resolution shrinks (zooming in), shrinks as
        // resolution grows (zooming out) — inversely proportional,
        // anchored at ReferenceResolution/ReferenceScale, then clamped.
        var rawScale = ReferenceScale * (ReferenceResolution / resolution);
        return Math.Clamp(rawScale, MinScale, MaxScale);
    }
}