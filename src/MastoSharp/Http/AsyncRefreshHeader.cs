using System.Globalization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Http;

/// <summary>
/// Reads Mastodon 4.5's <c>Mastodon-Async-Refresh</c> header
/// (<c>id="…", retry=5, result_count=2</c>), which says that the server started a background
/// refresh and when asking again may bring more.
/// </summary>
internal static class AsyncRefreshHeader {
    public const string Name = "Mastodon-Async-Refresh";

    /// <summary>Reads the header from a response, or returns null when it has none, or none with an ID.</summary>
    public static AsyncRefresh? Read(HttpResponseMessage response) =>
        response.Headers.TryGetValues(Name, out var values) ? Parse(string.Join(", ", values)) : null;

    /// <summary>Parses the header's value, or returns null when it has no ID.</summary>
    public static AsyncRefresh? Parse(string value) {
        string? id = null;
        int? retry = null;
        int? resultCount = null;

        foreach (var (key, item) in ReadParameters(value)) {
            if (key.Equals("id", StringComparison.OrdinalIgnoreCase)) {
                id = item;
            } else if (key.Equals("retry", StringComparison.OrdinalIgnoreCase)) {
                retry = ParseInt(item);
            } else if (key.Equals("result_count", StringComparison.OrdinalIgnoreCase)) {
                resultCount = ParseInt(item);
            }
        }

        return string.IsNullOrEmpty(id)
            ? null
            : new AsyncRefresh {
                Id = id,
                ResultCount = resultCount,
                RetryAfter = retry is { } seconds ? TimeSpan.FromSeconds(Math.Max(seconds, 0)) : null,
            };
    }

    private static int? ParseInt(string text) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    // Comma-separated key=value pairs; a value may be quoted, and a quoted value may hold a comma.
    private static IEnumerable<(string Key, string Value)> ReadParameters(string value) {
        var position = 0;

        while (position < value.Length) {
            var equals = value.IndexOf('=', position);

            if (equals < 0) {
                yield break;
            }

            var key = value[position..equals].Trim(' ', '\t', ',');
            position = equals + 1;

            while (position < value.Length && value[position] is ' ' or '\t') {
                position++;
            }

            string item;

            if (position < value.Length && value[position] == '"') {
                var closing = value.IndexOf('"', position + 1);
                closing = closing < 0 ? value.Length : closing;
                item = value[(position + 1)..closing];
                position = Math.Min(closing + 1, value.Length);
            } else {
                var comma = value.IndexOf(',', position);
                comma = comma < 0 ? value.Length : comma;
                item = value[position..comma].Trim();
                position = comma;
            }

            var next = value.IndexOf(',', position);
            position = next < 0 ? value.Length : next + 1;

            yield return (key, item);
        }
    }
}
