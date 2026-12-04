using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Where a server check stands (<see cref="AdminServerCheck.Status"/>). An open set: a value the
/// library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminServerCheckStatus>))]
public readonly record struct AdminServerCheckStatus(string? Value): IOpenEnum<AdminServerCheckStatus> {
    /// <summary>The check has not run yet (<c>unprocessed</c>).</summary>
    public static AdminServerCheckStatus Unprocessed { get; } = new("unprocessed");

    /// <summary>The check is running (<c>running</c>).</summary>
    public static AdminServerCheckStatus Running { get; } = new("running");

    /// <summary>The check found nothing to do (<c>ok</c>).</summary>
    public static AdminServerCheckStatus Ok { get; } = new("ok");

    /// <summary>The check found something to do (<c>pending</c>).</summary>
    public static AdminServerCheckStatus Pending { get; } = new("pending");

    /// <summary>The check itself failed (<c>error</c>).</summary>
    public static AdminServerCheckStatus Error { get; } = new("error");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminServerCheckStatus IOpenEnum<AdminServerCheckStatus>.FromValue(string value) => new(value);
}
