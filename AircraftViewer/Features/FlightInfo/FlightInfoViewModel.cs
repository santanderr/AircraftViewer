using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using AircraftViewer.Common;
using AircraftViewer.Common.Messages;
using AircraftViewer.Features.AircraftTracking.Services;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.Planespotters;
using AircraftViewer.ViewModels;

namespace AircraftViewer.Features.FlightInfo;

public partial class FlightInfoViewModel : ViewModelBase, IRecipient<AircraftSelectedMessage>
{
    private const int PlaceholderWidth = 640; // card width at 2x; the original is 3300 px

    // Shown while a photo loads, and for aircraft Planespotters has no photo of.
    private static readonly Bitmap Placeholder = LoadPlaceholder();

    private readonly PlanespottersPhotoSource _photos;
    private readonly AircraftPositionService _positionService;
    private readonly AircraftTypeLookup _typeLookup;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection), nameof(Name), nameof(Type), nameof(IcaoAddress),
        nameof(AltitudeMeters), nameof(AltitudeFeetText), nameof(AltitudeMetersText), nameof(SpeedKnotsText),
        nameof(SpeedKmhText), nameof(TrackText), nameof(PositionText), nameof(PositionTimeText))]
    private Aircraft? _selectedAircraft;

    [ObservableProperty] private bool _isOutOfDate;
    [ObservableProperty] private Bitmap? _photo = Placeholder;
    [ObservableProperty] private string? _photoCredit;
    [ObservableProperty] private string? _photoLink;

    public FlightInfoViewModel(
        PlanespottersPhotoSource photos, AircraftPositionService positionService, AircraftTypeLookup typeLookup)
    {
        _photos = photos;
        _positionService = positionService;
        _typeLookup = typeLookup;

        _positionService.AircraftUpdated += OnAircraftUpdated;
        _typeLookup.Updated += () => OnPropertyChanged(nameof(Type));
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public bool HasSelection => SelectedAircraft is not null;

    public string Name => Show(AircraftFormat.Name);
    public string Type => Show(a => _typeLookup.GetTypeCode(a.Icao) ?? "Unknown");
    public string IcaoAddress => Show(a => a.Icao.ToUpperInvariant());
    public double AltitudeMeters => SelectedAircraft?.Altitude ?? 0;
    public string AltitudeFeetText => Show(a => AircraftFormat.Feet(a.Altitude));
    public string AltitudeMetersText => Show(a => AircraftFormat.Meters(a.Altitude));
    public string SpeedKnotsText => Show(a => AircraftFormat.Knots(a.Speed));
    public string SpeedKmhText => Show(a => AircraftFormat.Kmh(a.Speed));
    public string TrackText => Show(a => AircraftFormat.Track(a.Trak));
    public string PositionText => Show(AircraftFormat.Position);

    // OpenSky leaves the time out for some aircraft; the parser then stores the Unix epoch.
    public string PositionTimeText => Show(a =>
        a.PosTime == DateTime.UnixEpoch ? "Time not reported" : $"at {a.PosTime.ToLocalTime():T}");

    public void Receive(AircraftSelectedMessage message)
    {
        var isNewAircraft = message.Value?.Icao != SelectedAircraft?.Icao;
        SelectedAircraft = message.Value;
        IsOutOfDate = false;

        if (isNewAircraft && message.Value is { } aircraft) _ = LoadPhotoAsync(aircraft);
    }

    [RelayCommand]
    private void Close() => WeakReferenceMessenger.Default.Send(new AircraftSelectedMessage(null));

    // Keep the open card current. An aircraft that left the area keeps its last known values.
    private void OnAircraftUpdated()
    {
        if (SelectedAircraft is not { } selected) return;

        var current = _positionService.Aircraft.FirstOrDefault(a => a.Icao == selected.Icao);
        IsOutOfDate = current is null;
        if (current is not null) SelectedAircraft = current;
    }

    private string Show(Func<Aircraft, string> format) => SelectedAircraft is { } a ? format(a) : "";

    private async Task LoadPhotoAsync(Aircraft aircraft)
    {
        Photo = Placeholder;
        PhotoCredit = "Loading photo…";
        PhotoLink = null;

        var photo = await _photos.GetPhotoAsync(aircraft.Icao);
        var bytes = photo is null ? null : await _photos.GetImageBytesAsync(photo.ThumbnailUrl);
        if (SelectedAircraft?.Icao != aircraft.Icao) return;

        PhotoCredit = "Stock photo, not this aircraft";
        if (photo is null || bytes is null) return;

        try
        {
            Photo = new Bitmap(new MemoryStream(bytes));
            PhotoCredit = $"Photo: {photo.Photographer} / Planespotters.net";
            PhotoLink = photo.PageUrl;
        }
        catch (Exception)
        {
            // Broken image data: keep the placeholder.
        }
    }

    private static Bitmap LoadPlaceholder()
    {
        using var stream = AssetLoader.Open(new Uri("avares://AircraftViewer/Assets/Images/Aircraft-plain.jpg"));
        return Bitmap.DecodeToWidth(stream, PlaceholderWidth);
    }
}
