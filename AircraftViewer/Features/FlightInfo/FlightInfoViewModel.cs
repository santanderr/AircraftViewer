using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using AircraftViewer.Common;
using AircraftViewer.Common.Messages;
using AircraftViewer.Infrastructure.Planespotters;
using AircraftViewer.ViewModels;

namespace AircraftViewer.Features.FlightInfo;

public partial class FlightInfoViewModel : ViewModelBase, IRecipient<AircraftSelectedMessage>
{
    // Shown while a photo loads, and for aircraft Planespotters has no photo of.
    private static readonly Bitmap Placeholder =
        new(AssetLoader.Open(new Uri("avares://AircraftViewer/Assets/Images/Aircraft-plain.jpg")));

    private readonly PlanespottersPhotoSource _photos;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(AltitudeColor))]
    private Aircraft? _selectedAircraft;

    [ObservableProperty] private Bitmap? _photo = Placeholder;
    [ObservableProperty] private string? _photoCredit;
    [ObservableProperty] private string? _photoLink;

    public bool HasSelection => SelectedAircraft is not null;

    public IBrush AltitudeColor => AltitudeColorMapper.GetAvaloniaBrush(SelectedAircraft?.Altitude ?? 0);

    public FlightInfoViewModel(PlanespottersPhotoSource photos)
    {
        _photos = photos;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public void Receive(AircraftSelectedMessage message)
    {
        SelectedAircraft = message.Value;
    }

    partial void OnSelectedAircraftChanged(Aircraft? value)
    {
        if (value is not null) _ = LoadPhotoAsync(value);
    }

    private async Task LoadPhotoAsync(Aircraft aircraft)
    {
        Photo = Placeholder;
        PhotoCredit = null;
        PhotoLink = null;

        var photo = await _photos.GetPhotoAsync(aircraft.Icao);
        if (photo is null || SelectedAircraft?.Icao != aircraft.Icao) return;

        var bytes = await _photos.GetImageBytesAsync(photo.ThumbnailUrl);
        if (bytes is null || SelectedAircraft?.Icao != aircraft.Icao) return;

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
}
