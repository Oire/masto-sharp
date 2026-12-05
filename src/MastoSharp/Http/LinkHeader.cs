using System.Globalization;

namespace Oire.MastoSharp.Http;

/// <summary>
/// Reads a response's <c>Link</c> header (RFC 8288) into the paging of the next (older) and
/// previous (newer) pages, from the query strings of its <c>rel="next"</c> and <c>rel="prev"</c>
/// links.
/// </summary>
internal static class LinkHeader {
    private const string HeaderName = "Link";

    private static readonly string MaxIdName = QueryBuilder.WireName(nameof(Paging.MaxId));
    private static readonly string MinIdName = QueryBuilder.WireName(nameof(Paging.MinId));
    private static readonly string SinceIdName = QueryBuilder.WireName(nameof(Paging.SinceId));
    private static readonly string LimitName = QueryBuilder.WireName(nameof(Paging.Limit));

    public static (Paging? Next, Paging? Previous) Read(HttpResponseMessage response) =>
        response.Headers.TryGetValues(HeaderName, out var values) ? Parse(string.Join(", ", values)) : (null, null);

    public static (Paging? Next, Paging? Previous) Parse(string? header) {
        Paging? next = null;
        Paging? previous = null;

        if (string.IsNullOrEmpty(header)) {
            return (next, previous);
        }

        var position = 0;

        while (position < header.Length) {
            var open = header.IndexOf('<', position);
            var close = open < 0 ? -1 : header.IndexOf('>', open + 1);

            if (close < 0) {
                break;
            }

            var target = header[(open + 1)..close];
            var end = FindEndOfLink(header, close + 1);
            var relations = ReadRelations(header[(close + 1)..end]);
            position = end + 1;

            if (relations.Contains("next", StringComparer.OrdinalIgnoreCase)) {
                next ??= ToPaging(target);
            }

            if (relations.Contains("prev", StringComparer.OrdinalIgnoreCase)
                || relations.Contains("previous", StringComparer.OrdinalIgnoreCase)) {
                previous ??= ToPaging(target);
            }
        }

        return (next, previous);
    }

    // A link's parameters end at the first comma outside a quoted string.
    private static int FindEndOfLink(string header, int start) {
        var quoted = false;

        for (var index = start; index < header.Length; index++) {
            switch (header[index]) {
                case '"':
                    quoted = !quoted;
                    break;
                case ',' when !quoted:
                    return index;
            }
        }

        return header.Length;
    }

    private static string[] ReadRelations(string parameters) {
        const StringSplitOptions Options = StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries;

        foreach (var parameter in parameters.Split(';', Options)) {
            var equals = parameter.IndexOf('=', StringComparison.Ordinal);

            if (equals > 0 && parameter[..equals].Trim().Equals("rel", StringComparison.OrdinalIgnoreCase)) {
                return parameter[(equals + 1)..].Trim().Trim('"')
                    .Split(' ', Options);
            }
        }

        return [];
    }

    // Null when the link carries no ID to page by, so that following it cannot start over.
    private static Paging? ToPaging(string target) {
        var questionMark = target.IndexOf('?', StringComparison.Ordinal);

        if (questionMark < 0) {
            return null;
        }

        var query = target[(questionMark + 1)..];
        var hash = query.IndexOf('#', StringComparison.Ordinal);

        if (hash >= 0) {
            query = query[..hash];
        }

        string? maxId = null, minId = null, sinceId = null;
        int? limit = null;

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries)) {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            var name = Uri.UnescapeDataString(equals < 0 ? pair : pair[..equals]);
            var value = equals < 0 ? string.Empty : Uri.UnescapeDataString(pair[(equals + 1)..]);

            if (value.Length == 0) {
                continue;
            }

            if (name == MaxIdName) {
                maxId = value;
            } else if (name == MinIdName) {
                minId = value;
            } else if (name == SinceIdName) {
                sinceId = value;
            } else if (name == LimitName
                && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)) {
                limit = parsed;
            }
        }

        return maxId is null && minId is null && sinceId is null ? null : new Paging(maxId, minId, sinceId, limit);
    }
}
