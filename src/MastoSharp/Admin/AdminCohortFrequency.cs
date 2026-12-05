using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// How long each bucket of the retention data is (<see cref="AdminCohort.Frequency"/>). An open
/// set: a value the library does not know is kept as the server sent it, and sent as given;
/// Mastodon reads any other value as <see cref="Day"/>.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminCohortFrequency>))]
public readonly record struct AdminCohortFrequency(string? Value): IOpenEnum<AdminCohortFrequency> {
    /// <summary>A day (<c>day</c>).</summary>
    public static AdminCohortFrequency Day { get; } = new("day");

    /// <summary>A month (<c>month</c>).</summary>
    public static AdminCohortFrequency Month { get; } = new("month");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminCohortFrequency IOpenEnum<AdminCohortFrequency>.FromValue(string value) => new(value);
}
