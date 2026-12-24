using System;

namespace AircraftViewer.Infrastructure.OpenSky;

/// <summary>What the last OpenSky fetch is doing, for the UI to show.</summary>
/// <param name="UpdatedAt">Local time of the fetch, when it succeeded.</param>
/// <param name="Error">What went wrong and what to do about it, when it failed.</param>
public sealed record FeedStatus(bool IsLoading, DateTime? UpdatedAt, string? Error)
{
    public static readonly FeedStatus Loading = new(true, null, null);
    public static FeedStatus Live(DateTime updatedAt) => new(false, updatedAt, null);
    public static FeedStatus Failed(string error) => new(false, null, error);
}
