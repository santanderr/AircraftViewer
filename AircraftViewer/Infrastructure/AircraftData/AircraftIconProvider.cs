using System;
using System.Collections.Generic;

namespace AircraftViewer.Infrastructure.AircraftData;

/// <summary>
/// Resolves an ICAO aircraft type designator (e.g. "A320", "B738") to a
/// Mapsui-compatible "embedded://" image path for use in ImageStyle.Image.
///
/// Source of the SVGs: https://github.com/RexKramer1/AircraftShapesSVG (GPL-3.0).
///
/// Mapsui v5 renders SVG content natively (via Svg.Skia under the hood) and
/// supports embedded .NET resources directly through the "embedded://"
/// scheme - so there's no need to rasterize to PNG or pre-rotate frames.
/// Rotation is handled per-feature via ImageStyle.SymbolRotation instead.
///
/// For this to work, the SVG files must be embedded resources (not Avalonia
/// resources) - see the .csproj change in the integration notes: they need
/// <EmbeddedResource Include="Assets\AircraftIcons\**\*.svg" /> so their
/// resource names become "AircraftViewer.Assets.AircraftIcons.A320.svg" etc.
/// </summary>
public static class AircraftIconProvider
{
    private const string ResourceNamespace = "AircraftViewer.Assets.AircraftIcons";
    private const string FallbackFile = "Unidentified";

    // The set of type codes actually shipped as SVGs under Assets/AircraftIcons.
    // Anything not in this set falls back to the generic "Unidentified" shape.
    private static readonly HashSet<string> KnownTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "A10","A124","A19N","A20N","A21N","A225","A306","A310","A318","A320","A321",
        "A332","A333","A337","A338","A339","A342","A343","A345","A346","A359","A35K",
        "A388","A3ST","A4","A400","AJET","AN12","AN26","AS21","AS32","AS65","AT45",
        "AT75","ATP","B190","B29","B350","B38M","B39M","B52","B703","B712","B722",
        "B733","B734","B735","B737","B738","B739","B742","B744","B748","B74S","B752",
        "B753","B762","B763","B764","B772","B773","B779","B77L","B77W","B788","B789",
        "B78X","BALL","BCS1","BCS3","BLCF","BN2P","C130","C160","C17","C172","C2",
        "C208","C25B","C295","C5M","C750","CL2T","CN35","CRJ2","CRJ7","CRJ9","CRJX",
        "D228","D328","DA42","DC10","DC3","DC87","DH8C","DH8D","DO27","DO28","E170",
        "E195","E300","E35L","E390","E3CF","E3TF","E737","E8","EC20","EC35","EC45",
        "EUFI","F15","F16","F18H","F18S","F22","F35","F406","F5","F50","FA7X","GAZL",
        "GL5T","GLF6","GYRO","H47","H60","H64","HAWK","HUNT","IL62","IL76","J328",
        "K35E","KC2","KC46","L159","LJ35","LYNX","M326","MD11","MI24","MIRA","MRF1",
        "NH90","P1","P180","P28A","P3","P8","PA46","PC12","PC6T","PC9","Q4","R135",
        "R44","RFAL","RJ85","S61","SB39","SC7","SF25","SF34","SGUP","SR22","ST75",
        "SU95","T204","T38","TIGR","U2","UH1","VF35",
    };

    /// <summary>
    /// Returns the "embedded://" path for the icon matching the given ICAO
    /// type designator, or the generic "Unidentified" shape if
    /// unknown/null/empty. Pass this directly to ImageStyle.Image.
    /// </summary>
    public static string GetIconPath(string? icaoTypeCode)
    {
        var fileName = (!string.IsNullOrWhiteSpace(icaoTypeCode) && KnownTypes.Contains(icaoTypeCode.Trim()))
            ? icaoTypeCode.Trim().ToUpperInvariant()
            : FallbackFile;

        return $"embedded://{ResourceNamespace}.{fileName}.svg";
    }
}
