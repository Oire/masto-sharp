using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// What severed the user's follow relationships, in a <see cref="RelationshipSeveranceEvent"/>.
/// An open set: a type the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<RelationshipSeveranceEventType>))]
public readonly record struct RelationshipSeveranceEventType(string? Value): IOpenEnum<RelationshipSeveranceEventType> {
    /// <summary>A moderator suspended a whole server (<c>domain_block</c>).</summary>
    public static RelationshipSeveranceEventType DomainBlock { get; } = new("domain_block");

    /// <summary>The user blocked a whole server (<c>user_domain_block</c>).</summary>
    public static RelationshipSeveranceEventType UserDomainBlock { get; } = new("user_domain_block");

    /// <summary>A moderator suspended one account (<c>account_suspension</c>).</summary>
    public static RelationshipSeveranceEventType AccountSuspension { get; } = new("account_suspension");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static RelationshipSeveranceEventType IOpenEnum<RelationshipSeveranceEventType>.FromValue(string value) =>
        new(value);
}
