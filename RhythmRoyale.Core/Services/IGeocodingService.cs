using System.Threading;
using System.Threading.Tasks;

namespace RhythmRoyale3.Services
{
    public interface IGeocodingService
    {
        /// <summary>
        /// Returns a ZIP/postal code for the given coordinates, or null if none found.
        /// </summary>
        Task<string?> GetZipCodeFromLocationAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default);
    }
}
