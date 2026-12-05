using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Where the user's appeal against a moderation decision stands, in an <see cref="Appeal"/>. An
/// open set: a state the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<AppealState>))]
public readonly record struct AppealState(string? Value): IOpenEnum<AppealState> {
    /// <summary>A moderator approved the appeal (<c>approved</c>).</summary>
    public static AppealState Approved { get; } = new("approved");

    /// <summary>A moderator rejected the appeal (<c>rejected</c>).</summary>
    public static AppealState Rejected { get; } = new("rejected");

    /// <summary>The appeal waits for a moderator (<c>pending</c>).</summary>
    public static AppealState Pending { get; } = new("pending");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AppealState IOpenEnum<AppealState>.FromValue(string value) => new(value);
}
