using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Where a background refresh stands (<see cref="AsyncRefresh.Status"/>). An open set: a value the
/// library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>running</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<AsyncRefreshStatus>))]
public readonly record struct AsyncRefreshStatus(string? Value): IOpenEnum<AsyncRefreshStatus> {
    /// <summary>The server is still fetching.</summary>
    public static AsyncRefreshStatus Running { get; } = new("running");

    /// <summary>
    /// The server has finished: asking again for the data now brings whatever it found, if
    /// <see cref="AsyncRefresh.ResultCount"/> says it found anything.
    /// </summary>
    public static AsyncRefreshStatus Finished { get; } = new("finished");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AsyncRefreshStatus IOpenEnum<AsyncRefreshStatus>.FromValue(string value) => new(value);
}
