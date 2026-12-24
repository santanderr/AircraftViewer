using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AircraftViewer.Infrastructure.AircraftData;

/// <summary>
/// Looks up an aircraft's ICAO type designator (e.g. "A320", "B738") from its ICAO24
/// address. OpenSky's live API doesn't send the type, so it comes from OpenSky's aircraft
/// database, a CSV of about 110 MB. The app uses the copy shipped next to it if there is a
/// complete one. Otherwise it downloads the file once and keeps it in the user's data folder.
///
/// Until the types are loaded, every type is unknown. <see cref="Updated"/> says when to look again.
/// Use this class from the UI thread; its events are raised there too.
/// </summary>
public sealed class AircraftTypeLookup
{
    // The newest of the monthly files, which OpenSky calls complete, unlike its aircraftDatabase.csv.
    // Newer ones would be listed at https://opensky-network.org/datasets/#metadata/
    private const string DatabaseUrl =
        "https://s3.opensky-network.org/data-samples/metadata/aircraft-database-complete-2025-08.csv";

    // HttpClient's own timeout ends once the headers have arrived, so a stalled download needs this one.
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _http;
    private readonly string _shippedPath;
    private readonly string _downloadedPath;

    private IReadOnlyDictionary<string, string> _types = AircraftDatabaseCsv.Empty.Types;

    public AircraftTypeLookup(HttpClient http, string shippedPath, string downloadedPath)
    {
        _http = http;
        _shippedPath = shippedPath;
        _downloadedPath = downloadedPath;
    }

    /// <summary>Raised when types have been loaded.</summary>
    public event Action? Updated;

    public event Action<TypeDatabaseStatus>? StatusChanged;

    public TypeDatabaseStatus Status { get; private set; } = TypeDatabaseStatus.Idle;

    /// <summary>Returns the ICAO type designator for an ICAO24 address, or null if unknown.</summary>
    public string? GetTypeCode(string icao24) => _types.GetValueOrDefault(icao24.Trim());

    /// <summary>Loads the types, downloading the database if there is no complete copy yet.</summary>
    public async Task LoadAsync()
    {
        var shipped = await Task.Run(() => TryRead(_shippedPath));
        if (shipped.IsComplete)
        {
            SetTypes(shipped);
            return;
        }

        // Only a complete download is ever saved here, so it needs no further check.
        var downloaded = await Task.Run(() => TryRead(_downloadedPath));
        if (downloaded.Types.Count > 0)
        {
            SetTypes(downloaded);
            return;
        }

        // Part of the types is better than none while the download runs, or if it fails.
        if (shipped.Types.Count > 0) SetTypes(shipped);
        await DownloadAsync();
    }

    /// <summary>Downloads the database and loads the types from it. Does nothing if that is already running.</summary>
    public async Task DownloadAsync()
    {
        if (Status.IsDownloading) return;
        SetStatus(TypeDatabaseStatus.Downloading(null));

        // Reports arrive on the UI thread, possibly after the download has ended.
        var progress = new Progress<int>(percent =>
        {
            if (Status.IsDownloading) SetStatus(TypeDatabaseStatus.Downloading(percent));
        });

        try
        {
            SetTypes(await Task.Run(() => DownloadToFileAsync(progress)));
            SetStatus(TypeDatabaseStatus.Idle);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AircraftTypeLookup] Download failed: {ex.Message}");
            var effect = _types.Count > 0 ? "Some aircraft types are missing" : "Aircraft types are unknown";
            SetStatus(TypeDatabaseStatus.Failed(
                $"{effect} because the aircraft database couldn't be downloaded. Check your internet connection, then try again."));
        }
    }

    private void SetTypes(AircraftDatabaseCsv database)
    {
        _types = database.Types;
        Console.WriteLine($"[AircraftTypeLookup] Loaded the types of {_types.Count} aircraft");
        Updated?.Invoke();
    }

    private void SetStatus(TypeDatabaseStatus status)
    {
        Status = status;
        StatusChanged?.Invoke(status);
    }

    private async Task<AircraftDatabaseCsv> DownloadToFileAsync(IProgress<int> progress)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_downloadedPath)!);

        // Its own name, so that two running copies of the app don't write to the same file.
        var partialPath = $"{_downloadedPath}.{Guid.NewGuid():N}.part";
        try
        {
            var isSizeChecked = await FetchAsync(partialPath, progress);

            var database = AircraftDatabaseCsv.Read(partialPath);
            if (database.Types.Count == 0)
                throw new InvalidDataException("The server didn't send an aircraft database.");
            if (!isSizeChecked && !database.IsComplete)
                throw new InvalidDataException("The download was cut off.");

            File.Move(partialPath, _downloadedPath, overwrite: true);
            return database;
        }
        finally
        {
            File.Delete(partialPath);
        }
    }

    /// <returns>True if the server sent the file's size. HttpClient then fails if the download is cut off.</returns>
    private async Task<bool> FetchAsync(string path, IProgress<int> progress)
    {
        using var stall = new CancellationTokenSource();

        using var response = await _http.GetAsync(DatabaseUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        var size = response.Content.Headers.ContentLength;

        await using var source = await response.Content.ReadAsStreamAsync();
        await using var target = File.Create(path);

        var buffer = new byte[81920];
        long received = 0;
        var lastPercent = -1;

        while (true)
        {
            stall.CancelAfter(StallTimeout);
            var count = await source.ReadAsync(buffer, stall.Token);
            if (count == 0) return size is not null;

            await target.WriteAsync(buffer.AsMemory(0, count));
            received += count;

            if (size is not > 0) continue;
            var percent = (int)(received * 100 / size.Value);
            if (percent == lastPercent) continue;

            progress.Report(percent);
            lastPercent = percent;
        }
    }

    private static AircraftDatabaseCsv TryRead(string path)
    {
        try
        {
            return File.Exists(path) ? AircraftDatabaseCsv.Read(path) : AircraftDatabaseCsv.Empty;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[AircraftTypeLookup] Can't read {path}: {ex.Message}");
            return AircraftDatabaseCsv.Empty;
        }
    }
}
