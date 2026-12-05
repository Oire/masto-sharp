using System.Globalization;
using System.Text.Json;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The <c>expires_in</c> of a filter body, v1 and v2 alike, which has three states: left out (no
/// change, or no expiry for a new filter), <c>null</c> (no expiry from now on), and a number of
/// whole seconds. A <see cref="JsonElement"/> holds all three: its default is not written (the
/// body's <c>WhenWritingDefault</c>), and a parsed <c>null</c> is.
/// </summary>
internal static class FilterExpiry {
    private static readonly JsonElement Never = Parse("null");

    /// <summary>
    /// Refuses an expiry shorter than one second, which Mastodon would read as one that has
    /// passed already; <see cref="Timeout.InfiniteTimeSpan"/> means no expiry and passes.
    /// </summary>
    public static void Validate(TimeSpan? expiresIn, string paramName) {
        if (expiresIn is { } length && length != Timeout.InfiniteTimeSpan && length < TimeSpan.FromSeconds(1)) {
            throw new ArgumentOutOfRangeException(
                paramName, length,
                "A filter expires at least one second from now; use Timeout.InfiniteTimeSpan for a filter that does not expire.");
        }
    }

    public static JsonElement ToJson(TimeSpan? expiresIn) => expiresIn switch {
        null => default,
        { } length when length == Timeout.InfiniteTimeSpan => Never,
        { } length => Parse(((long)length.TotalSeconds).ToString(CultureInfo.InvariantCulture)),
    };

    private static JsonElement Parse(string json) {
        using var document = JsonDocument.Parse(json);

        return document.RootElement.Clone();
    }
}
