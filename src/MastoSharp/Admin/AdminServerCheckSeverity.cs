using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// How much what a server check found matters (<see cref="AdminServerCheck.Severity"/>). An open
/// set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminServerCheckSeverity>))]
public readonly record struct AdminServerCheckSeverity(string? Value): IOpenEnum<AdminServerCheckSeverity> {
    /// <summary>It needs fixing now (<c>critical</c>).</summary>
    public static AdminServerCheckSeverity Critical { get; } = new("critical");

    /// <summary>It should be fixed (<c>warning</c>).</summary>
    public static AdminServerCheckSeverity Warning { get; } = new("warning");

    /// <summary>It could be better (<c>suggestion</c>).</summary>
    public static AdminServerCheckSeverity Suggestion { get; } = new("suggestion");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminServerCheckSeverity IOpenEnum<AdminServerCheckSeverity>.FromValue(string value) => new(value);
}
