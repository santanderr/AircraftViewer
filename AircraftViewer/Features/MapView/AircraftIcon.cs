using System;
using System.Reflection;
using Mapsui.Styles;
using SkiaSharp;
using Svg;
using Svg.Skia;

namespace AircraftViewer.Features.MapView;

/// <summary>
/// One aircraft silhouette. Parsing an SVG takes tens of milliseconds, so it is
/// done once per type on a background thread; <see cref="Picture"/> stays null
/// until then (and forever if the file is broken).
/// </summary>
internal sealed class AircraftIcon(string path)
{
    private const string EmbeddedScheme = "embedded://";

    private volatile SKPicture? _picture;

    public SKPicture? Picture => _picture;

    public void Load()
    {
        try
        {
            var resourceName = path[EmbeddedScheme.Length..];
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                               ?? throw new InvalidOperationException("resource not found");
            var document = SvgDocument.Open<SvgDocument>(stream);

            // White, so each plane can be tinted to any color when it is drawn.
            // Dark outlines stay dark under the tint.
            foreach (var element in SvgColorModifier.GetAllElements(document.Children))
            {
                if (element.Fill is not null)
                    element.Fill = new SvgColourServer(System.Drawing.Color.White);
            }

            // Not disposed: the SKSvg owns the picture, which lives as long as the app.
            _picture = new SKSvg().FromSvgDocument(document);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AircraftIcon] Failed to load {path}: {ex.Message}");
        }
    }
}
