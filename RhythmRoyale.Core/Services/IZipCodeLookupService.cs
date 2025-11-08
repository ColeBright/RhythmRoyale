// Using directive: brings in collection interfaces like IEnumerable and IReadOnlyDictionary.
using System.Collections.Generic;

namespace RhythmRoyale3.Services // Namespace: groups related service contracts for your app.
{
    /// <summary>
    /// Contract for a ZIP/postal-code lookup that returns an HTML snippet (e.g., a SoundCloud iframe)
    /// to be displayed in a WebView. Implementations may support exact 5-digit ZIPs and/or
    /// 3-digit prefix fallbacks (e.g., "606" applying to any 606xx) depending on the chosen strategy.
    /// </summary>
    public interface IZipCodeLookupService // Interface: defines the read/write operations for ZIP→HTML mappings.
    {
        /// <summary>
        /// Returns the HTML snippet associated with the specified ZIP/postal code, or <c>null</c> if no mapping exists.
        /// The returned value should be a safe HTML fragment or a full document suitable for <see cref="Microsoft.Maui.Controls.HtmlWebViewSource"/>.
        /// Implementations may normalize input (e.g., trimming ZIP+4 to 5 digits) and/or apply prefix fallback logic.
        /// </summary>
        /// <param name="zip">
        /// The user-provided ZIP/postal code; callers may pass formats like "60614", "60614-1234", or even "606".
        /// </param>
        /// <returns>
        /// The HTML snippet bound to the given code (e.g., an <c>&lt;iframe&gt;</c> embed), or <c>null</c> if not found.
        /// </returns>
        string? GetEmbedHtmlForZip(string zip); // Lookup: main read API used by the ViewModel/UI.

        /// <summary>
        /// Adds a new mapping or replaces an existing one for a single ZIP/prefix.
        /// Implementations should normalize the key (e.g., to 5 digits or 3-digit prefix) before storage.
        /// </summary>
        /// <param name="zip">The ZIP/prefix key to upsert (e.g., "60614" or "606").</param>
        /// <param name="embedHtml">
        /// The HTML snippet to associate. This can be a full HTML document or a fragment such as an <c>&lt;iframe&gt;</c>.
        /// </param>
        void Upsert(string zip, string embedHtml); // Write: add/replace a single mapping.

        /// <summary>
        /// Adds or replaces multiple ZIP→HTML mappings in one operation.
        /// Implementations may iterate and call <see cref="Upsert(string, string)"/> for each item.
        /// </summary>
        /// <param name="mappings">
        /// A sequence of key/value pairs where the key is the ZIP/prefix and the value is the HTML snippet.
        /// </param>
        void UpsertRange(IEnumerable<KeyValuePair<string, string>> mappings); // Write: bulk add/replace.

        /// <summary>
        /// Removes the mapping for the specified ZIP/prefix, if present.
        /// </summary>
        /// <param name="zip">The ZIP/prefix key to remove.</param>
        /// <returns>
        /// <c>true</c> if a mapping was found and removed; otherwise, <c>false</c>.
        /// </returns>
        bool Remove(string zip); // Write: delete a single mapping.

        /// <summary>
        /// Removes all mappings from the store. Use with care.
        /// </summary>
        void Clear(); // Write: wipe all entries.

        /// <summary>
        /// Returns an immutable snapshot of the current ZIP→HTML mappings.
        /// Useful for diagnostics, exporting, or showing the configured rules in a UI.
        /// </summary>
        /// <returns>
        /// A read-only dictionary view of all mappings at the time of the call.
        /// </returns>
        IReadOnlyDictionary<string, string> Snapshot(); // Read: enumerate current configuration.
    } // end interface
} // end namespace
