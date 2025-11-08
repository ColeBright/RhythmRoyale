using RhythmRoyale3.Models;

namespace RhythmRoyale3.Services
{
    public interface ILocationService
    {
        /// <summary>Gets the current device location or null if unavailable.</summary>
        Task<LocationDto?> GetCurrentLocationAsync(CancellationToken cancellationToken = default);

        /// <summary>Requests/ensures location permission; returns true if granted.</summary>
        Task<bool> RequestLocationPermissionAsync(CancellationToken cancellationToken = default);

        /// <summary>Returns a quick check whether location is effectively usable.</summary>
        bool IsLocationEnabled();
    }
}
