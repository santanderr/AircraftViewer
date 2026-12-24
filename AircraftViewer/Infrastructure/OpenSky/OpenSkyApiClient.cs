using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AircraftViewer.Infrastructure.OpenSky;

public sealed class OpenSkyApiClient
{
    private const string StatesUrl = "https://opensky-network.org/api/states/all";
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(90);

    // Startup view: Hamburg, at the same radius a double-click fetches.
    private const double HomeLatitude = 53.5511;
    private const double HomeLongitude = 9.9937;
    private const double HomeRadiusKm = 200;

    private Bounds _bounds = ForRadius(HomeLatitude, HomeLongitude, HomeRadiusKm);

    private readonly HttpClient _http;
    private readonly OpenSkyAuthService _auth;

    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    public event Action<string>? StatesReceived;

    /// <summary>Raised on the thread pool as each fetch starts, succeeds or fails.</summary>
    public event Action<FeedStatus>? StatusChanged;

    public OpenSkyApiClient(HttpClient http, OpenSkyAuthService auth)
    {
        _http = http;
        _auth = auth;
    }

    public void Start()
    {
        if (_loopTask is not null)
            return;

        _cts = new CancellationTokenSource();
        var bounds = _bounds;
        _loopTask = Task.Run(() => PollLoopAsync(bounds, _cts.Token));
    }

    /// <summary>Fetches the current area again now instead of after the current interval.</summary>
    public void Refresh()
    {
        Stop();
        Start();
    }

    /// <summary>
    /// Fetches (and keeps polling) everything within the given bounds, in degrees,
    /// starting immediately.
    /// </summary>
    public void SetArea(double south, double west, double north, double east)
    {
        _bounds = new Bounds(south, west, north, east);

        // Restart so the new area is fetched now instead of after the current interval.
        Stop();
        Start();
    }

    private static Bounds ForRadius(double latitude, double longitude, double radiusKm)
    {
        const double kmPerDegree = 111.32;
        var deltaLat = radiusKm / kmPerDegree;
        var deltaLon = Math.Min(radiusKm / (kmPerDegree * Math.Cos(latitude * Math.PI / 180)), 180.0);

        return new Bounds(latitude - deltaLat, longitude - deltaLon,
                          latitude + deltaLat, longitude + deltaLon);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
        _loopTask = null;
    }

    private async Task PollLoopAsync(Bounds bounds, CancellationToken ct)
    {
        // Invariant culture: a German locale would otherwise send "50,5" and get a 400.
        var requestUrl = string.Create(CultureInfo.InvariantCulture,
            $"{StatesUrl}?lamin={bounds.LaMin}&lomin={bounds.LoMin}&lamax={bounds.LaMax}&lomax={bounds.LoMax}");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                StatusChanged?.Invoke(FeedStatus.Loading);
                Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss}] [OpenSkyApiClient] Requesting token...");
                var token = await _auth.GetValidTokenAsync(ct);

                using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
                request.Headers.Authorization = new("Bearer", token);

                using var response = await _http.SendAsync(request, ct);
                Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss}] [OpenSkyApiClient] HTTP {(int)response.StatusCode} {response.StatusCode}");
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(ct);
                Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss}] [OpenSkyApiClient] Received {json.Length} bytes");

                StatesReceived?.Invoke(json);
                StatusChanged?.Invoke(FeedStatus.Live(DateTime.Now));
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss}] [OpenSkyApiClient] ERROR: {ex.GetType().Name}: {ex.Message}");
                if (!ct.IsCancellationRequested)
                    StatusChanged?.Invoke(FeedStatus.Failed(Describe(ex)));
            }

            try
            {
                await Task.Delay(PollInterval, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private static string Describe(Exception ex) => ex switch
    {
        OpenSkyCredentialsException =>
            "Add a valid clientId and clientSecret to the .env file next to the app.",
        HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } =>
            "The OpenSky request limit is used up. Try again later.",
        HttpRequestException { StatusCode: { } code } =>
            $"OpenSky returned an error ({(int)code}). Retrying every {PollInterval.TotalSeconds:0} seconds.",
        HttpRequestException =>
            $"Check the internet connection. Retrying every {PollInterval.TotalSeconds:0} seconds.",
        _ => $"OpenSky sent an unexpected reply. Retrying every {PollInterval.TotalSeconds:0} seconds.",
    };

    // shortcut: OpenSky only takes a bbox, so this is a square around the point —
    // aircraft in the corners can be up to 41% further away than radiusKm.
    private readonly record struct Bounds(double LaMin, double LoMin, double LaMax, double LoMax);
}