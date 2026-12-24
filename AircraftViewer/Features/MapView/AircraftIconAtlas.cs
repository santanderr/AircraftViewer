using System;
using System.Collections.Generic;
using SkiaSharp;

namespace AircraftViewer.Features.MapView;

/// <summary>
/// All loaded icons rasterized side by side into one image, so that any number
/// of planes can be drawn with a single DrawAtlas call.
/// Only used from the render thread.
/// </summary>
internal sealed class AircraftIconAtlas : IDisposable
{
    // Transparent border that keeps neighbouring icons from bleeding into each other.
    private const int Padding = 1;

    private readonly Dictionary<AircraftIcon, Sprite> _sprites = new();

    public SKImage Image { get; }

    /// <summary>Number of icons in the atlas; it is outdated once more have loaded.</summary>
    public int IconCount => _sprites.Count;

    public AircraftIconAtlas(IReadOnlyList<AircraftIcon> icons, int cellSize)
    {
        var columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(icons.Count)));
        var rows = Math.Max(1, (icons.Count + columns - 1) / columns);

        using var surface = SKSurface.Create(new SKImageInfo(columns * cellSize, rows * cellSize));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        for (var i = 0; i < icons.Count; i++)
        {
            var picture = icons[i].Picture!;
            var bounds = picture.CullRect;
            var nativeSize = Math.Max(bounds.Width, bounds.Height);
            var pixelsPerUnit = (cellSize - 2 * Padding) / nativeSize;
            var cell = SKRectI.Create(i % columns * cellSize, i / columns * cellSize, cellSize, cellSize);

            canvas.Save();
            canvas.ClipRect(cell);
            canvas.Translate(cell.MidX, cell.MidY);
            canvas.Scale(pixelsPerUnit);
            canvas.Translate(-bounds.MidX, -bounds.MidY);
            canvas.DrawPicture(picture);
            canvas.Restore();
            canvas.Flush();

            var area = FindIconArea(surface.PeekPixels(), cell);
            var center = new SKPoint(cell.MidX - area.Left, cell.MidY - area.Top);
            _sprites[icons[i]] = new Sprite(area, center, 1 / pixelsPerUnit);
        }

        Image = surface.Snapshot();
    }

    // SVG canvases are mostly empty around the plane. Drawing only the part with
    // the plane in it saves most of the pixel work per sprite.
    private static SKRectI FindIconArea(SKPixmap pixmap, SKRectI cell)
    {
        var pixels = pixmap.GetPixelSpan<int>();
        var stride = pixmap.RowBytes / sizeof(int);
        var (left, top, right, bottom) = (cell.Right, cell.Bottom, cell.Left, cell.Top);

        for (var y = cell.Top; y < cell.Bottom; y++)
        {
            for (var x = cell.Left; x < cell.Right; x++)
            {
                if (pixels[y * stride + x] == 0) continue;
                (left, right) = (Math.Min(left, x), Math.Max(right, x + 1));
                (top, bottom) = (Math.Min(top, y), Math.Max(bottom, y + 1));
            }
        }

        if (left >= right) return cell;

        var area = new SKRectI(left - Padding, top - Padding, right + Padding, bottom + Padding);
        area.Intersect(cell);
        return area;
    }

    public bool TryGetSprite(AircraftIcon icon, out Sprite sprite) => _sprites.TryGetValue(icon, out sprite);

    public void Dispose() => Image.Dispose();

    /// <param name="Area">Where the icon is in <see cref="Image"/>.</param>
    /// <param name="Center">The point the icon rotates around, relative to the area's corner.</param>
    /// <param name="UnitsPerPixel">Scale that brings the icon back to the SVG's own size.</param>
    public readonly record struct Sprite(SKRect Area, SKPoint Center, float UnitsPerPixel);
}
