using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Where an account stands in a <see cref="Collection"/> (<see cref="CollectionItem.State"/>): whether
/// it has agreed to be featured. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>). An
/// open set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>accepted</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<CollectionItemState>))]
public readonly record struct CollectionItemState(string? Value): IOpenEnum<CollectionItemState> {
    /// <summary>
    /// The account's consent to be featured could not be verified yet (an account on another
    /// server, which has not answered). Only the collection's owner sees such an item.
    /// </summary>
    public static CollectionItemState Pending { get; } = new("pending");

    /// <summary>The account has agreed to be featured in the collection.</summary>
    public static CollectionItemState Accepted { get; } = new("accepted");

    /// <summary>The account declined to be featured in the collection.</summary>
    public static CollectionItemState Rejected { get; } = new("rejected");

    /// <summary>
    /// The account withdrew its consent to be featured (<see cref="Api.CollectionsApi.RevokeAsync"/>).
    /// </summary>
    public static CollectionItemState Revoked { get; } = new("revoked");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static CollectionItemState IOpenEnum<CollectionItemState>.FromValue(string value) => new(value);
}
