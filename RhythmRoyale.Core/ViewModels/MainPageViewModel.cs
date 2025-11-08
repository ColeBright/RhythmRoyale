using System;
using System.Reflection.Emit;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;   // ObservableObject, [ObservableProperty]
using CommunityToolkit.Mvvm.Input;            // [RelayCommand]
using RhythmRoyale3.Services;

namespace RhythmRoyale3.ViewModels;

public partial class MainPageViewModel : ObservableObject, IAsyncDisposable
{
    private readonly ILocationService _locationService;
    private readonly IGeocodingService _geocodingService;
    private readonly IZipCodeLookupService _zipLookup;
    private readonly IZipChangeMonitor _zipMonitor;

    private bool _monitorSubscribed;

    public MainPageViewModel(
        ILocationService locationService,
        IGeocodingService geocodingService,
        IZipCodeLookupService zipLookup,
        IZipChangeMonitor zipMonitor)
    {
        _locationService = locationService;
        _geocodingService = geocodingService;
        _zipLookup = zipLookup;
        _zipMonitor = zipMonitor;

        // Subscribe once; monitor raises events on zip changes
        _zipMonitor.ZipChanged += OnZipChanged;
        _monitorSubscribed = true;

        LocationStatus = "Unknown";
    }

    // === Observable state (Toolkit generates public PascalCase properties) ===
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? lastError;

    [ObservableProperty] private string locationStatus;
    [ObservableProperty] private double? latitude;
    [ObservableProperty] private double? longitude;

    [ObservableProperty] private string? zipCode;
    [ObservableProperty] private string? embedHtml;

    [ObservableProperty] private bool isMonitoring; // reflects monitor running state (best-effort)

    // === Commands ===

    /// <summary>
    /// Get permission, read device location, reverse-geocode to ZIP, then pick the embed for that ZIP.
    /// </summary>
    [RelayCommand]
    public async Task RefreshLocationAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        LastError = null;

        try
        {
            var granted = await _locationService.RequestLocationPermissionAsync();
            LocationStatus = granted ? "Permission granted" : "Permission denied";
            if (!granted) return;

            var loc = await _locationService.GetCurrentLocationAsync();
            if (loc is null)
            {
                LocationStatus = "Location unavailable";
                return;
            }

            Latitude = loc.Latitude;
            Longitude = loc.Longitude;
            LocationStatus = "Location acquired";

            var zip = await _geocodingService.GetZipCodeFromLocationAsync(loc.Latitude, loc.Longitude);
            ZipCode = zip;
            EmbedHtml = string.IsNullOrWhiteSpace(zip) ? null : _zipLookup.GetEmbedHtmlForZip(zip!);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Look up an embed by a user-entered ZIP (or the bound ZipCode if not provided).
    /// </summary>
    [RelayCommand]
    public Task LookupByZipAsync(string? zip = null)
    {
        zip ??= ZipCode;
        EmbedHtml = string.IsNullOrWhiteSpace(zip) ? null : _zipLookup.GetEmbedHtmlForZip(zip!);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Start background ZIP monitoring (polls periodically; raises when ZIP actually changes).
    /// </summary>
    [RelayCommand]
    public async Task StartZipMonitoringAsync()
    {
        try
        {
            // Reasonable defaults: poll every 30s, ignore moves < 250m
            await _zipMonitor.StartAsync(TimeSpan.FromSeconds(30), distanceMetersThreshold: 250);
            IsMonitoring = true;

            // Optionally perform an immediate refresh so UI is populated
            if (string.IsNullOrWhiteSpace(ZipCode))
                await RefreshLocationAsync();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    /// <summary>
    /// Stop background ZIP monitoring.
    /// </summary>
    [RelayCommand]
    public async Task StopZipMonitoringAsync()
    {
        await _zipMonitor.StopAsync();
        IsMonitoring = false;
    }

    // === Event handling & cleanup ===

    private void OnZipChanged(object? sender, string newZip)
    {
        // Update bound ZIP and derive the embed
        ZipCode = newZip;
        EmbedHtml = _zipLookup.GetEmbedHtmlForZip(newZip);
    }

    public async ValueTask DisposeAsync()
    {
        // Unhook event and stop monitor to avoid leaks when VM is GC’d
        if (_monitorSubscribed)
        {
            _zipMonitor.ZipChanged -= OnZipChanged;
            _monitorSubscribed = false;
        }
        await _zipMonitor.DisposeAsync();
    }
}
