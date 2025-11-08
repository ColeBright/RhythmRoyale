using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;
using RhythmRoyale3.Models;
using RhythmRoyale3.Services;

namespace RhythmRoyale3.Services;

public sealed class MauiLocationService : ILocationService
{
    public async Task<LocationDto?> GetCurrentLocationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            var location = await Geolocation.GetLocationAsync(request, cancellationToken);
            return location is null ? null : new LocationDto(location.Latitude, location.Longitude);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> RequestLocationPermissionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            return status == PermissionStatus.Granted;
        }
        catch
        {
            return false;
        }
    }

    public bool IsLocationEnabled()
    {
        try
        {
            var status = Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>()
                                    .GetAwaiter().GetResult();
            return status == PermissionStatus.Granted;
        }
        catch
        {
            return false;
        }
    }
}
