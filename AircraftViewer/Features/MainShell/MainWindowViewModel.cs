using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AircraftViewer.Features.AircraftList;
using AircraftViewer.Features.AircraftTracking.Services;
using AircraftViewer.Features.FlightInfo;
using AircraftViewer.Features.MapView;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.OpenSky;
using AircraftViewer.Infrastructure.Planespotters;
using AircraftViewer.ViewModels;

namespace AircraftViewer.Features.MainShell;

public partial class MainWindowViewModel : ViewModelBase
{
    public MapViewModel Map { get; }
    public AircraftListViewModel AircraftList { get; }
    public FlightInfoViewModel FlightInfo { get; }

    [ObservableProperty] private bool _isSidebarOpen = true;

    /// <summary>The build's version, without the "+commit" part.</summary>
    public string Version { get; } =
        typeof(MainWindowViewModel).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "";

    private readonly AircraftPositionService _positionService;

    public MainWindowViewModel() : this(new HttpClient())
    {
    }

    public MainWindowViewModel(HttpClient httpClient)
    {
        var credentialsPath = Path.Combine(AppContext.BaseDirectory, ".env");
        var authService = new OpenSkyAuthService(httpClient, credentialsPath);
        var apiClient = new OpenSkyApiClient(httpClient, authService);

        _positionService = new AircraftPositionService(apiClient);

        var typeLookup = new AircraftTypeLookup(httpClient,
            shippedPath: Path.Combine(AppContext.BaseDirectory, "Assets", "AircraftDb", "aircraftDatabase.csv"),
            downloadedPath: Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
                "AircraftViewer", "aircraftDatabase.csv"));

        Map = new MapViewModel(_positionService, typeLookup);
        AircraftList = new AircraftListViewModel(_positionService, typeLookup);
        FlightInfo = new FlightInfoViewModel(new PlanespottersPhotoSource(httpClient), _positionService, typeLookup);

        _positionService.Start();
        _ = typeLookup.LoadAsync();
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarOpen = !IsSidebarOpen;
}
