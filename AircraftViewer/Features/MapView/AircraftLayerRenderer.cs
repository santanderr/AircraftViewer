using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Rendering.Skia;
using Mapsui.Rendering.Skia.Extensions;
using SkiaSharp;
using AircraftViewer.Common;

namespace AircraftViewer.Features.MapView;

/// <summary>
/// Draws an <see cref="AircraftMapLayer"/> with one DrawAtlas call per frame,
/// regardless of the number of planes. Runs on the render thread.
/// </summary>
internal sealed class AircraftLayerRenderer
{
    private const string Name = "aircraft";

    private static readonly SKColor DefaultColor = SKColor.Parse("#E8C547");
    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.None);

    // Icon canvas width in device pixels. The next size up is used and scaled
    // down by at most half, which keeps icons sharp at every zoom level.
    private static readonly int[] CellSizes = [32, 64, 128, 256];
    private const float IconCanvasSize = 302;

    private static readonly ConditionalWeakTable<AircraftMapLayer, AircraftLayerRenderer> Renderers = new();

    private readonly Dictionary<int, AircraftIconAtlas> _atlases = new();
    private SKRect[] _sprites = [];
    private SKRotationScaleMatrix[] _transforms = [];
    private SKColor[] _colors = [];

    public static string Register()
    {
        MapRenderer.RegisterLayerRenderer(Name, static (canvas, viewport, layer, _) =>
        {
            if (layer is AircraftMapLayer aircraftLayer)
                Renderers.GetOrCreateValue(aircraftLayer).Draw(canvas, viewport, aircraftLayer);
        });
        return Name;
    }

    private void Draw(SKCanvas canvas, Viewport viewport, AircraftMapLayer layer)
    {
        var snapshot = layer.Current;
        if (snapshot.Planes.Length == 0) return;

        var scale = (float)AircraftMapLayer.GetIconScale(viewport.Resolution);
        var iconPixels = IconCanvasSize * scale * canvas.TotalMatrix.ScaleX;

        // Zoomed in this far there are few planes on screen, but an atlas would be huge.
        var atlas = iconPixels <= CellSizes[^1] ? GetAtlas(snapshot, iconPixels) : null;

        if (_sprites.Length != snapshot.Planes.Length)
        {
            _sprites = new SKRect[snapshot.Planes.Length];
            _transforms = new SKRotationScaleMatrix[snapshot.Planes.Length];
            _colors = new SKColor[snapshot.Planes.Length];
        }

        var margin = IconCanvasSize * scale;
        var count = 0;
        AircraftMapLayer.Plane? selected = null;

        foreach (var plane in snapshot.Planes)
        {
            // Kept for last, so that it is drawn on top.
            if (snapshot.SelectedIcao is not null && plane.Aircraft.Icao == snapshot.SelectedIcao)
                selected = plane;
            else
                DrawPlane(plane, DefaultColor);
        }

        if (selected is { } selectedPlane)
            DrawPlane(selectedPlane, AltitudeColorMapper.GetMapsuiColor(selectedPlane.Aircraft.Altitude).ToSkia());

        if (atlas is null || count == 0) return;

        // DrawAtlas only takes whole arrays, so the unused rest becomes zero-sized sprites.
        Array.Clear(_sprites, count, _sprites.Length - count);
        Array.Clear(_transforms, count, _transforms.Length - count);
        canvas.DrawAtlas(atlas.Image, _sprites, _transforms, _colors, SKBlendMode.Modulate, Sampling, null);

        void DrawPlane(in AircraftMapLayer.Plane plane, SKColor color)
        {
            var (x, y) = viewport.WorldToScreenXY(plane.X, plane.Y);
            if (x < -margin || y < -margin || x > viewport.Width + margin || y > viewport.Height + margin) return;

            var rotation = (float)(plane.Aircraft.Trak + viewport.Rotation);

            if (atlas is null)
            {
                DrawPicture(canvas, plane.Icon.Picture ?? layer.FallbackIcon.Picture, (float)x, (float)y, scale, rotation, color);
                return;
            }

            if (!atlas.TryGetSprite(plane.Icon, out var sprite) &&
                !atlas.TryGetSprite(layer.FallbackIcon, out sprite)) return;

            _sprites[count] = sprite.Area;
            _transforms[count] = SKRotationScaleMatrix.CreateDegrees(scale * sprite.UnitsPerPixel, rotation,
                (float)x, (float)y, sprite.Center.X, sprite.Center.Y);
            _colors[count] = color;
            count++;
        }
    }

    private static void DrawPicture(SKCanvas canvas, SKPicture? picture, float x, float y, float scale, float rotation, SKColor color)
    {
        if (picture is null) return;

        using var tint = SKColorFilter.CreateBlendMode(color, SKBlendMode.Modulate);
        using var paint = new SKPaint { ColorFilter = tint };

        canvas.Save();
        canvas.Translate(x, y);
        canvas.Scale(scale);
        canvas.RotateDegrees(rotation);
        canvas.Translate(-picture.CullRect.MidX, -picture.CullRect.MidY);
        canvas.DrawPicture(picture, paint);
        canvas.Restore();
    }

    private AircraftIconAtlas GetAtlas(AircraftMapLayer.Snapshot snapshot, float iconPixels)
    {
        var cellSize = CellSizes.First(size => size >= iconPixels);
        var loadedCount = snapshot.Icons.Count(icon => icon.Picture is not null);

        if (_atlases.TryGetValue(cellSize, out var atlas))
        {
            if (atlas.IconCount >= loadedCount) return atlas;
            atlas.Dispose();
        }

        return _atlases[cellSize] = new AircraftIconAtlas(
            snapshot.Icons.Where(icon => icon.Picture is not null).ToList(), cellSize);
    }
}
