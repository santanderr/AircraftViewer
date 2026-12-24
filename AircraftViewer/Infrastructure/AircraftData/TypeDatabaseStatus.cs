namespace AircraftViewer.Infrastructure.AircraftData;

/// <summary>Whether the aircraft types are available, for the UI to show.</summary>
/// <param name="DownloadPercent">Progress of a running download, when the server sent the file's size.</param>
/// <param name="Error">What went wrong and what to do about it, when the download failed.</param>
public sealed record TypeDatabaseStatus(bool IsDownloading, int? DownloadPercent, string? Error)
{
    public static readonly TypeDatabaseStatus Idle = new(false, null, null);
    public static TypeDatabaseStatus Downloading(int? percent) => new(true, percent, null);
    public static TypeDatabaseStatus Failed(string error) => new(false, null, error);
}
