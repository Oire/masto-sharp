using System.Globalization;
using System.Text;
using System.Text.Json;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Http;

/// <summary>
/// Builds a query string from C# names, which it turns into the wire's snake_case with the same
/// policy as <c>MastodonJsonContext</c> (<c>MaxId</c> becomes <c>max_id</c>). A null value is
/// left out; an array is written <c>types[]=a&amp;types[]=b</c>.
/// </summary>
internal sealed class QueryBuilder {
    private readonly List<KeyValuePair<string, string>> parameters = [];

    /// <summary>Gets whether no parameter was added.</summary>
    public bool IsEmpty => parameters.Count == 0;

    /// <summary>Turns a C# name into its wire name.</summary>
    public static string WireName(string name) => JsonNamingPolicy.SnakeCaseLower.ConvertName(name);

    public QueryBuilder Add(string name, string? value) {
        if (value is not null) {
            parameters.Add(new(WireName(name), value));
        }

        return this;
    }

    public QueryBuilder Add(string name, long? value) =>
        Add(name, value?.ToString(CultureInfo.InvariantCulture));

    public QueryBuilder Add(string name, bool? value) =>
        Add(name, value switch {
            true => "true",
            false => "false",
            null => null,
        });

    public QueryBuilder AddArray(string name, IEnumerable<string>? values) {
        if (values is not null) {
            var wireName = WireName(name) + "[]";

            foreach (var value in values) {
                parameters.Add(new(wireName, value));
            }
        }

        return this;
    }

    /// <summary>Adds an array of open-enum values by their wire values, leaving out a default (null) one.</summary>
    public QueryBuilder AddArray<T>(string name, IEnumerable<T>? values) where T : struct, IOpenEnum<T> =>
        AddArray(name, values?.Select(value => value.Value).OfType<string>());

    /// <summary>
    /// Creates a form body (<c>application/x-www-form-urlencoded</c>) of the same parameters, for
    /// the OAuth endpoints.
    /// </summary>
    public FormUrlEncodedContent ToFormContent() => new(parameters);

    /// <summary>
    /// Gets the query string, without the leading <c>?</c>; empty when no parameter was added.
    /// </summary>
    public override string ToString() {
        var builder = new StringBuilder();

        foreach (var (name, value) in parameters) {
            if (builder.Length > 0) {
                builder.Append('&');
            }

            // An array's brackets stay as they are, as Mastodon's own clients send them.
            var isArray = name.EndsWith("[]", StringComparison.Ordinal);
            builder.Append(Uri.EscapeDataString(isArray ? name[..^2] : name));

            if (isArray) {
                builder.Append("[]");
            }

            builder.Append('=').Append(Uri.EscapeDataString(value));
        }

        return builder.ToString();
    }
}
