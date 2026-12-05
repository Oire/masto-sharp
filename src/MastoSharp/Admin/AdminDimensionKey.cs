using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Which qualitative data <see cref="AdminMetricsApi.GetDimensionsAsync"/> reads
/// (<see cref="AdminDimension.Key"/>). An open set: a value the library does not know is kept as
/// the server sent it, and sent as given.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminDimensionKey>))]
public readonly record struct AdminDimensionKey(string? Value): IOpenEnum<AdminDimensionKey> {
    /// <summary>The languages most used in local posts (<c>languages</c>).</summary>
    public static AdminDimensionKey Languages { get; } = new("languages");

    /// <summary>The apps most used for local posts (<c>sources</c>).</summary>
    public static AdminDimensionKey Sources { get; } = new("sources");

    /// <summary>The other servers that sent the most posts (<c>servers</c>).</summary>
    public static AdminDimensionKey Servers { get; } = new("servers");

    /// <summary>The space the server's database, cache and media use (<c>space_usage</c>).</summary>
    public static AdminDimensionKey SpaceUsage { get; } = new("space_usage");

    /// <summary>The versions of the server's software (<c>software_versions</c>).</summary>
    public static AdminDimensionKey SoftwareVersions { get; } = new("software_versions");

    /// <summary>The servers that post a trending hashtag the most, for its ID (<c>tag_servers</c>).</summary>
    public static AdminDimensionKey TagServers { get; } = new("tag_servers");

    /// <summary>The languages most used in posts with a trending hashtag, for its ID (<c>tag_languages</c>).</summary>
    public static AdminDimensionKey TagLanguages { get; } = new("tag_languages");

    /// <summary>The most followed accounts of another server, for its domain (<c>instance_accounts</c>).</summary>
    public static AdminDimensionKey InstanceAccounts { get; } = new("instance_accounts");

    /// <summary>The languages most used on another server, for its domain (<c>instance_languages</c>).</summary>
    public static AdminDimensionKey InstanceLanguages { get; } = new("instance_languages");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminDimensionKey IOpenEnum<AdminDimensionKey>.FromValue(string value) => new(value);
}
