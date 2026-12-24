using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace AircraftViewer.Infrastructure.OpenSky;

/// <summary>The OpenSky credentials are missing, incomplete or rejected.</summary>
public sealed class OpenSkyCredentialsException(string message) : Exception(message);

public sealed class OpenSkyAuthService
{
    private const string TokenEndpoint =
        "https://auth.opensky-network.org/auth/realms/opensky-network/protocol/openid-connect/token";

    private readonly HttpClient _http;
    private readonly string _credentialsPath;

    private string? _cachedToken;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public OpenSkyAuthService(HttpClient http, string credentialsPath)
    {
        _http = http;
        _credentialsPath = credentialsPath;
    }

    /// <summary>
    /// Returns a cached token if still valid, otherwise requests a new one.
    /// Safe to call concurrently; only one refresh happens at a time.
    /// </summary>
    public async Task<string> GetValidTokenAsync(CancellationToken ct = default)
    {
        // 30s safety margin before actual expiry
        if (_cachedToken is not null && DateTimeOffset.UtcNow < _expiresAt - TimeSpan.FromSeconds(30))
            return _cachedToken;

        await _refreshLock.WaitAsync(ct);
        try
        {
            // Re-check: another caller may have refreshed while we waited.
            if (_cachedToken is not null && DateTimeOffset.UtcNow < _expiresAt - TimeSpan.FromSeconds(30))
                return _cachedToken;

            // Read on every token request, so a corrected .env works without a restart.
            var credentials = LoadCredentials();

            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = credentials.ClientId,
                ["client_secret"] = credentials.ClientSecret,
            };

            using var response = await _http.PostAsync(TokenEndpoint, new FormUrlEncodedContent(form), ct);
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
                throw new OpenSkyCredentialsException("OpenSky rejected the credentials.");
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct)
                          ?? throw new InvalidOperationException("Empty token response from OpenSky auth server.");

            _cachedToken = payload.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(payload.ExpiresIn);

            return _cachedToken;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private OpenSkyCredentials LoadCredentials()
    {
        try
        {
            return OpenSkyCredentials.Load(_credentialsPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            throw new OpenSkyCredentialsException(ex.Message);
        }
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public required string AccessToken { get; init; }

        [JsonPropertyName("expires_in")]
        public required int ExpiresIn { get; init; }
    }
}