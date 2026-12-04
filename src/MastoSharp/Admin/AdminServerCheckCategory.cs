using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// How Mastodon's dashboard sorts a server check (<see cref="AdminServerCheck.Category"/>): its
/// <see cref="AdminServerCheck.Severity"/> while it has something to do, and otherwise what became
/// of it. An open set: a value the library does not know is kept as the server sent it, and
/// round-trips.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminServerCheckCategory>))]
public readonly record struct AdminServerCheckCategory(string? Value): IOpenEnum<AdminServerCheckCategory> {
    /// <summary>Something to do now (<c>critical</c>).</summary>
    public static AdminServerCheckCategory Critical { get; } = new("critical");

    /// <summary>Something that should be done (<c>warning</c>).</summary>
    public static AdminServerCheckCategory Warning { get; } = new("warning");

    /// <summary>Something that could be done (<c>suggestion</c>).</summary>
    public static AdminServerCheckCategory Suggestion { get; } = new("suggestion");

    /// <summary>Nothing to do (<c>completed</c>).</summary>
    public static AdminServerCheckCategory Completed { get; } = new("completed");

    /// <summary>Not run yet, or running (<c>unprocessed</c>).</summary>
    public static AdminServerCheckCategory Unprocessed { get; } = new("unprocessed");

    /// <summary>The check itself failed (<c>error</c>).</summary>
    public static AdminServerCheckCategory Error { get; } = new("error");

    /// <summary>An administrator ignores the check (<c>ignored</c>).</summary>
    public static AdminServerCheckCategory Ignored { get; } = new("ignored");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminServerCheckCategory IOpenEnum<AdminServerCheckCategory>.FromValue(string value) => new(value);
}
