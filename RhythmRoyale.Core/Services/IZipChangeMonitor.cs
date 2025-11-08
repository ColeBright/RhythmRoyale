using System;
using System.Threading;
using System.Threading.Tasks;

namespace RhythmRoyale3.Services
{
    public interface IZipChangeMonitor : IAsyncDisposable
    {
        event EventHandler<string>? ZipChanged;

        /// Last observed ZIP (null until first successful lookup).
        string? CurrentZip { get; }

        /// Start polling (e.g., every 30s) and raise ZipChanged when it changes.
        Task StartAsync(TimeSpan? pollInterval = null,
                        double distanceMetersThreshold = 250,
                        CancellationToken cancellationToken = default);

        /// Stop polling.
        Task StopAsync();
    }
}
