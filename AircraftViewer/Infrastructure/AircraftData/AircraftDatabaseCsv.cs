using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AircraftViewer.Infrastructure.AircraftData;

/// <summary>
/// The content of OpenSky's aircraft database CSV that the app needs: the ICAO type
/// designator (e.g. "A320") for each ICAO24 address. OpenSky publishes two versions of the
/// file, with different columns and different quotes (' or "). Both work.
/// </summary>
/// <param name="Types">Type designator by ICAO24 address. Empty if the file isn't the expected CSV.</param>
/// <param name="IsComplete">False if the file ends in the middle of a row, i.e. its download was cut off.</param>
public sealed record AircraftDatabaseCsv(IReadOnlyDictionary<string, string> Types, bool IsComplete)
{
    public static readonly AircraftDatabaseCsv Empty = new(new Dictionary<string, string>(), false);

    public static AircraftDatabaseCsv Read(string path)
    {
        using var reader = new StreamReader(path);

        if (reader.ReadLine() is not { } header) return Empty;

        var quote = header.StartsWith('\'') ? '\'' : '"';
        var columns = SplitLine(header, quote);
        var icaoIndex = Array.IndexOf(columns, "icao24");
        var typeIndex = Array.IndexOf(columns, "typecode");
        if (icaoIndex < 0 || typeIndex < 0) return Empty;

        var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var isLastRowWhole = false;

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = SplitLine(line, quote);
            isLastRowWhole = fields.Length >= columns.Length;
            if (fields.Length <= Math.Max(icaoIndex, typeIndex)) continue;

            var icao = fields[icaoIndex].Trim();
            var type = fields[typeIndex].Trim().ToUpperInvariant();
            if (icao.Length > 0 && type.Length > 0) types[icao] = type;
        }

        return new AircraftDatabaseCsv(types, isLastRowWhole);
    }

    // Some quoted fields contain commas, e.g. operator names.
    private static string[] SplitLine(string line, char quote)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (c == quote)
            {
                // Two quotes inside a quoted field stand for one.
                if (inQuotes && i + 1 < line.Length && line[i + 1] == quote)
                {
                    current.Append(quote);
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
