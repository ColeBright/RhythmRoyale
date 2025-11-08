using System;
using System.Threading;
using System.Threading.Tasks;

namespace RhythmRoyale3.Services
{
    public sealed class ZipChangeMonitor : IZipChangeMonitor
    {
        private readonly ILocationService _loc;
        private readonly IGeocodingService _geo;

        private PeriodicTimer? _timer;
        private CancellationTokenSource? _cts;
        private (double lat, double lon)? _lastPos;
        private string? _currentZip;

        public event EventHandler<string>? ZipChanged;
        public string? CurrentZip => _currentZip;

        public ZipChangeMonitor(ILocationService loc, IGeocodingService geo)
        {
            _loc = loc;
            _geo = geo;
        }

        public async Task StartAsync(TimeSpan? pollInterval = null,
                                     double distanceMetersThreshold = 250,
                                     CancellationToken cancellationToken = default)
        {
            await StopAsync(); // ensure clean start

            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _timer = new PeriodicTimer(pollInterval ?? TimeSpan.FromSeconds(30));

            // do an immediate tick
            _ = Tick(distanceMetersThreshold, _cts.Token);

            _ = Task.Run(async () =>
            {
                try
                {
                    while (await _timer!.WaitForNextTickAsync(_cts!.Token))
                        await Tick(distanceMetersThreshold, _cts.Token);
                }
                catch (OperationCanceledException) { /* normal */ }
            }, _cts.Token);
        }

        public Task StopAsync()
        {
            _timer?.Dispose();
            _timer = null;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            return Task.CompletedTask;
        }

        public async ValueTask DisposeAsync() => await StopAsync();

        private async Task Tick(double distanceMetersThreshold, CancellationToken ct)
        {
            var pos = await _loc.GetCurrentLocationAsync(ct);
            if (pos is null) return;

            var newPos = (pos.Latitude, pos.Longitude);

            // If we have a previous position, skip small moves to save battery/requests
            if (_lastPos is { } last)
            {
                var moved = HaversineMeters(last.lat, last.lon, newPos.Item1, newPos.Item2);
                if (moved < distanceMetersThreshold) return;
            }

            _lastPos = newPos;

            var zip = await _geo.GetZipCodeFromLocationAsync(newPos.Item1, newPos.Item2, ct);
            if (string.IsNullOrWhiteSpace(zip)) return;

            if (!string.Equals(zip, _currentZip, StringComparison.Ordinal))
            {
                _currentZip = zip;
                ZipChanged?.Invoke(this, zip);
            }
        }

        // Simple Haversine distance in meters (avoid MAUI types in Core)
        private static double HaversineMeters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000.0; // Earth radius (m)
            double dLat = ToRad(lat2 - lat1), dLon = ToRad(lon2 - lon1);
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
        private static double ToRad(double d) => d * Math.PI / 180.0;
    }
}
