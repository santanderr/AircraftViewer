using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace AircraftViewer.Infrastructure.Planespotters;

public record AircraftPhoto(string ThumbnailUrl, string PageUrl, string Photographer);

/// <summary>
/// Planespotters.net photo API (https://www.planespotters.net/photo/api).
/// Their terms require a descriptive User-Agent with a contact address, the
/// photographer credited next to the image, and the image linking back to
/// <see cref="AircraftPhoto.PageUrl"/>. Images may only be held in memory.
/// </summary>
public sealed class PlanespottersPhotoSource(HttpClient http)
{
    private const string UserAgent = "AircraftViewer/1.0 (+https://github.com/quantumsine/AircraftViewer)";

    // Caches misses too (null), so aircraft without photos aren't re-queried.
    private readonly ConcurrentDictionary<string, AircraftPhoto?> _cache = new();

    public async Task<AircraftPhoto?> GetPhotoAsync(string icao24, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(icao24)) return null;

        icao24 = icao24.ToLowerInvariant();
        if (_cache.TryGetValue(icao24, out var cached)) return cached;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.planespotters.net/pub/photos/hex/{icao24}");
            request.Headers.UserAgent.ParseAdd(UserAgent);

            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) return null; // e.g. 403/429: don't cache, allow a retry later

            var payload = await response.Content.ReadFromJsonAsync<PhotoResponse>(ct);
            var photo = payload?.Photos?.FirstOrDefault();
            var result = photo is null
                ? null
                : new AircraftPhoto(photo.ThumbnailLarge.Src, photo.Link, photo.Photographer);

            _cache[icao24] = result;
            return result;
        }
        catch (Exception)
        {
            return null; // don't cache network/parse errors
        }
    }

    /// <summary>Downloads the image bytes exactly from the URL the API returned.</summary>
    public async Task<byte[]?> GetImageBytesAsync(string url, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync(url, ct);
            return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync(ct) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed record PhotoResponse([property: JsonPropertyName("photos")] List<PhotoDto>? Photos);

    private sealed record PhotoDto(
        [property: JsonPropertyName("thumbnail_large")] ThumbDto ThumbnailLarge,
        [property: JsonPropertyName("link")] string Link,
        [property: JsonPropertyName("photographer")] string Photographer);

    private sealed record ThumbDto([property: JsonPropertyName("src")] string Src);
}
