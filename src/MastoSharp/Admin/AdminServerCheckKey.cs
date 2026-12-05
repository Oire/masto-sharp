using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Which of the server's checks an <see cref="AdminServerCheck"/> is (<see cref="AdminServerCheck.Key"/>).
/// An open set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminServerCheckKey>))]
public readonly record struct AdminServerCheckKey(string? Value): IOpenEnum<AdminServerCheckKey> {
    /// <summary>Whether the database's migrations have all run (<c>database_schema</c>).</summary>
    public static AdminServerCheckKey DatabaseSchema { get; } = new("database_schema");

    /// <summary>Whether Elasticsearch is reachable and set up well (<c>elastic_search</c>).</summary>
    public static AdminServerCheckKey ElasticSearch { get; } = new("elastic_search");

    /// <summary>Whether uploaded media can be listed by anyone (<c>media_privacy</c>).</summary>
    public static AdminServerCheckKey MediaPrivacy { get; } = new("media_privacy");

    /// <summary>Whether the server has rules (<c>rules</c>).</summary>
    public static AdminServerCheckKey Rules { get; } = new("rules");

    /// <summary>Whether a Sidekiq process serves every queue (<c>sidekiq_process</c>).</summary>
    public static AdminServerCheckKey SidekiqProcess { get; } = new("sidekiq_process");

    /// <summary>Whether a newer Mastodon is out (<c>software_version</c>).</summary>
    public static AdminServerCheckKey SoftwareVersion { get; } = new("software_version");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminServerCheckKey IOpenEnum<AdminServerCheckKey>.FromValue(string value) => new(value);
}
