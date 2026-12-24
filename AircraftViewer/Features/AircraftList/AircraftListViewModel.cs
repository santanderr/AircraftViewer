using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using AircraftViewer.Common;
using AircraftViewer.Common.Messages;
using AircraftViewer.Features.AircraftTracking.Services;
using AircraftViewer.Infrastructure.AircraftData;
using AircraftViewer.Infrastructure.OpenSky;
using AircraftViewer.ViewModels;

namespace AircraftViewer.Features.AircraftList;

/// <summary>The sidebar: every aircraft in the loaded area, search, and the feed's status.</summary>
public partial class AircraftListViewModel : ViewModelBase, IRecipient<AircraftSelectedMessage>
{
    private readonly AircraftPositionService _positionService;
    private readonly AircraftTypeLookup _typeLookup;

    private List<AircraftRow> _allRows = [];
    private string? _selectedIcao;
    private bool _isSyncingSelection;

    // Replaced as a whole on each update: one change notification instead of one per aircraft.
    [ObservableProperty] private IReadOnlyList<AircraftRow> _rows = [];
    [ObservableProperty] private AircraftRow? _selectedRow;
    [ObservableProperty] private string _searchText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(HasError), nameof(EmptyTitle), nameof(EmptyHint), nameof(IsEmpty))]
    private FeedStatus _status = FeedStatus.Loading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypeDownloadText), nameof(HasTypeError))]
    private TypeDatabaseStatus _typeStatus = TypeDatabaseStatus.Idle;

    public AircraftListViewModel(AircraftPositionService positionService, AircraftTypeLookup typeLookup)
    {
        _positionService = positionService;
        _typeLookup = typeLookup;

        _positionService.AircraftUpdated += OnAircraftUpdated;
        _positionService.StatusChanged += status => Status = status;
        _typeLookup.Updated += OnAircraftUpdated;
        _typeLookup.StatusChanged += status => TypeStatus = status;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public bool HasError => Status.Error is not null;

    public string StatusText => Status switch
    {
        { IsLoading: true } => "Loading aircraft…",
        { Error: not null } => "Unable to load aircraft",
        _ when IsSearching => $"{Rows.Count:N0} of {_allRows.Count:N0} aircraft",
        _ => $"{_allRows.Count:N0} aircraft, updated {Status.UpdatedAt:t}",
    };

    public bool HasTypeError => TypeStatus.Error is not null;

    public string TypeDownloadText => TypeStatus.DownloadPercent is { } percent
        ? $"Downloading aircraft types… {percent}%"
        : "Downloading aircraft types…";

    // An error has its own message, so the list doesn't add a second one.
    public bool IsEmpty => Rows.Count == 0 && !Status.IsLoading && !HasError;

    private bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

    public string EmptyTitle => IsSearching ? $"No results for “{SearchText.Trim()}”" : "No aircraft in this area";

    public string EmptyHint => IsSearching
        ? "Search by callsign, aircraft type or ICAO address."
        : "Move the map, then choose Load this area.";

    public void Receive(AircraftSelectedMessage message)
    {
        _selectedIcao = message.Value?.Icao;
        SyncSelectedRow();
    }

    [RelayCommand]
    private void Retry() => _positionService.Refresh();

    [RelayCommand]
    private Task RetryTypes() => _typeLookup.DownloadAsync();

    partial void OnSearchTextChanged(string value) => ApplySearch();

    partial void OnSelectedRowChanged(AircraftRow? value)
    {
        if (_isSyncingSelection || value is null) return;
        WeakReferenceMessenger.Default.Send(new AircraftSelectedMessage(value.Aircraft));
    }

    private void OnAircraftUpdated()
    {
        _allRows = _positionService.Aircraft
            .Select(a => new AircraftRow(a, _typeLookup.GetTypeCode(a.Icao)))
            .OrderBy(r => string.IsNullOrWhiteSpace(r.Aircraft.Callsign)) // no callsign: last
            .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        ApplySearch();
    }

    private void ApplySearch()
    {
        var search = SearchText.Trim();

        // The list control clears its selection when the rows change. That is not the user deselecting.
        _isSyncingSelection = true;
        Rows = search.Length == 0 ? _allRows : _allRows.Where(r => r.Matches(search)).ToList();
        SyncSelectedRow();

        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyTitle));
        OnPropertyChanged(nameof(EmptyHint));
    }

    private void SyncSelectedRow()
    {
        _isSyncingSelection = true;
        SelectedRow = _selectedIcao is null ? null : Rows.FirstOrDefault(r => r.Aircraft.Icao == _selectedIcao);
        _isSyncingSelection = false;
    }
}
