using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RhythmRoyale3.Services
{
    public class HttpGeocodingService : IGeocodingService
    {
        private readonly HttpClient _httpClient;
        public HttpGeocodingService(HttpClient? httpClient = null)
            => _httpClient = httpClient ?? new HttpClient();

        public async Task<string?> GetZipCodeFromLocationAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var url = $"https://api.bigdatacloud.net/data/reverse-geocode-client?latitude={latitude}&longitude={longitude}&localityLanguage=en";

                using var response = await _httpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode) return null;

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                var data = await JsonSerializer.DeserializeAsync<JsonElement>(stream, cancellationToken: cancellationToken);
                if (data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null) return null;

                if (data.TryGetProperty("postcode", out var postcode)) return postcode.GetString();

                if (data.TryGetProperty("localityInfo", out var localityInfo) &&
                    localityInfo.TryGetProperty("administrative", out var administrative))
                {
                    foreach (var item in administrative.EnumerateArray())
                    {
                        if (item.TryGetProperty("name", out var name) &&
                            item.TryGetProperty("order", out var order) &&
                            order.GetInt32() == 6)
                        {
                            return name.GetString();
                        }
                    }
                }
                return null;
            }
            catch { return null; }
        }
    }
}
