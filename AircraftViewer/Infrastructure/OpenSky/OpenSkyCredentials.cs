using System;
using System.Collections.Generic;
using System.IO;

namespace AircraftViewer.Infrastructure.OpenSky;

/// <summary>
/// Maps onto the .env file (AppContext.BaseDirectory, .gitignored) holding
/// <c>clientId</c> and <c>clientSecret</c>.
/// </summary>
public sealed class OpenSkyCredentials
{
    public required string ClientId { get; init; }

    public required string ClientSecret { get; init; }

    public static OpenSkyCredentials Load(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in File.ReadAllLines(path))
        {
            var entry = line.Trim();
            if (entry.Length > 0 && entry[0] == '\uFEFF')
            {
                entry = entry[1..].Trim();
            }

            if (entry.Length == 0 || entry.StartsWith('#'))
            {
                continue;
            }

            var separator = entry.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = entry[..separator].Trim();
            var value = entry[(separator + 1)..].Trim().Trim('"', '\'');
            values[key] = value;
        }

        return new OpenSkyCredentials
        {
            ClientId = values.GetValueOrDefault("clientId")
                       ?? throw new InvalidOperationException($"'{path}' is missing 'clientId'."),
            ClientSecret = values.GetValueOrDefault("clientSecret")
                           ?? throw new InvalidOperationException($"'{path}' is missing 'clientSecret'."),
        };
    }
}
