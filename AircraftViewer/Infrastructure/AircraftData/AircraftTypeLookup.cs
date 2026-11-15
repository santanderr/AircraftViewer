using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AircraftViewer.Infrastructure.AircraftData;

/// <summary>
/// Looks up an aircraft's ICAO type designator (e.g. "A320", "B738") from its
/// ICAO24 hex address, using a local snapshot of the OpenSky aircraft
/// database CSV (icao24 -> typecode). OpenSky's live state-vector API does
/// not include type info directly, and there is no per-request metadata
/// endpoint suitable for polling - so this is a bulk lookup built once from
/// a downloaded CSV snapshot, not a network call per aircraft.
///
/// Get a snapshot from:
///   https://opensky-network.org/data/aircraft
///   (or the direct sample: https://s3.opensky-network.org/data-samples/metadata/aircraftDatabase.csv)
///
/// Expected header (OpenSky's format as of 2026):
///   icao24,registration,manufacturericao,manufacturername,model,typecode,
///   serialnumber,linenumber,icaoaircrafttype,operator,operatorcallsign,
///   operatoricao,operatoriata,owner,testreg,registered,reguntil,status,
///   built,firstflightdate,seatconfiguration,engines,modes,adsb,acars,
///   notes,categoryDescription
///
/// Only icao24 (col 0) and typecode (col 5) are used here.
/// </summary>
public sealed class AircraftTypeLookup
{
    private readonly Dictionary<string, string> _icaoToType;

    private AircraftTypeLookup(Dictionary<string, string> icaoToType)
    {
        _icaoToType = icaoToType;
    }

    /// <summary>
    /// Loads the lookup table from a CSV file on disk. Safe to call with a
    /// missing/invalid path - returns an empty lookup (everything falls back
    /// to "unknown type") rather than throwing, so a missing DB file never
    /// takes down the app.
    /// </summary>
    public static AircraftTypeLookup LoadFromCsv(string csvPath)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!File.Exists(csvPath))
        {
            Console.WriteLine($"[AircraftTypeLookup] CSV not found at {csvPath} - type lookups disabled.");
            return new AircraftTypeLookup(map);
        }

        try
        {
            using var reader = new StreamReader(csvPath);

            var header = reader.ReadLine();
            if (header is null)
                return new AircraftTypeLookup(map);

            var columns = SplitCsvLine(header);
            var icaoIdx = Array.IndexOf(columns, "icao24");
            var typeIdx = Array.IndexOf(columns, "typecode");

            if (icaoIdx < 0 || typeIdx < 0)
            {
                Console.WriteLine("[AircraftTypeLookup] CSV header missing icao24/typecode columns.");
                return new AircraftTypeLookup(map);
            }

            int loaded = 0;
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var fields = SplitCsvLine(line);
                if (fields.Length <= Math.Max(icaoIdx, typeIdx)) continue;

                var icao = fields[icaoIdx].Trim().ToLowerInvariant();
                var type = fields[typeIdx].Trim().ToUpperInvariant();

                if (icao.Length == 0 || type.Length == 0) continue;

                map[icao] = type;
                loaded++;
            }

            Console.WriteLine($"[AircraftTypeLookup] Loaded {loaded} icao24->type mappings from {csvPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AircraftTypeLookup] Failed to load {csvPath}: {ex.Message}");
        }

        return new AircraftTypeLookup(map);
    }

    /// <summary>Returns the ICAO type designator for a given icao24 hex, or null if unknown.</summary>
    public string? GetTypeCode(string icao24)
    {
        if (string.IsNullOrWhiteSpace(icao24)) return null;
        return _icaoToType.TryGetValue(icao24.Trim(), out var type) ? type : null;
    }

    // Minimal CSV splitter that handles quoted fields (OpenSky's export
    // quotes every field, including empty ones, and some contain commas
    // inside quotes, e.g. operator names).
    private static string[] SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else
            {
                if (c == '"')
                    inQuotes = true;
                else if (c == ',')
                {
                    fields.Add(current.ToString());
                    current.Clear();
                }
                else
                    current.Append(c);
            }
        }
        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
