using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RhythmRoyale3.Services
{
    public sealed class ZipCodeLookupService : IZipCodeLookupService
    {
        private static readonly Regex Digits = new(@"^\d{3,5}$", RegexOptions.Compiled);
        private readonly ConcurrentDictionary<string, string> _map;

        public ZipCodeLookupService(IEnumerable<KeyValuePair<string, string>>? initial = null)
        {
            _map = new ConcurrentDictionary<string, string>(
                initial?.Select(kv => new KeyValuePair<string, string>(NormalizeKey(kv.Key)!, WrapHtml(kv.Value)))
                ?? Enumerable.Empty<KeyValuePair<string, string>>(),
                comparer: StringComparer.Ordinal);
        }

        public string? GetEmbedHtmlForZip(string zip)
        {
            var key5 = NormalizeTo5(zip);
            if (key5 is null) return null;

            if (_map.TryGetValue(key5, out var html)) return html;

            var key3 = key5[..3];
            return _map.TryGetValue(key3, out html) ? html : null;
        }

        public void Upsert(string zip, string embedHtml)
        {
            var key = NormalizeKey(zip)
                ?? throw new ArgumentException("ZIP key must be 3 or 5 digits (or ZIP+4 that reduces to 5).", nameof(zip));

            _map[key] = WrapHtml(embedHtml);
        }

        public void UpsertRange(IEnumerable<KeyValuePair<string, string>> mappings)
        {
            foreach (var (zip, html) in mappings) Upsert(zip, html);
        }

        public bool Remove(string zip)
        {
            var key = NormalizeKey(zip);
            return key is not null && _map.TryRemove(key, out _);
        }

        public void Clear() => _map.Clear();

        public IReadOnlyDictionary<string, string> Snapshot() => new Dictionary<string, string>(_map);

        // Accepts "60614", "60614-1234", "606" → returns 5 or 3 chars
        private static string? NormalizeKey(string zip)
        {
            if (string.IsNullOrWhiteSpace(zip)) return null;
            var digits = new string(zip.Where(char.IsDigit).ToArray());
            if (digits.Length >= 5) digits = digits[..5];
            else if (digits.Length >= 3) digits = digits[..3];
            else return null;
            return Digits.IsMatch(digits) ? digits : null;
        }

        private static string? NormalizeTo5(string zip)
        {
            if (string.IsNullOrWhiteSpace(zip)) return null;
            var digits = new string(zip.Where(char.IsDigit).ToArray());
            if (digits.Length < 5) return null;
            return digits[..5];
        }

        // If caller passed only an <iframe> (or raw chunk), wrap into a minimal HTML doc
        private static string WrapHtml(string html) =>
            html.Contains("<html", StringComparison.OrdinalIgnoreCase)
                ? html
                : $"<!doctype html><html><head><meta name='viewport' content='width=device-width,initial-scale=1' /></head><body style='margin:0'>{html}</body></html>";
    }
}
