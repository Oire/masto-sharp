using System.Text.Json.Serialization;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// What kind of interaction waits for the author's approval in an <see cref="InteractionRequest"/>.
/// An open set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>reply</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<InteractionRequestType>))]
public readonly record struct InteractionRequestType(string? Value): IOpenEnum<InteractionRequestType> {
    /// <summary>
    /// Someone favorited the post (liked it, in Mastodon 5.0's interface). On the wire the type
    /// spells the word the British way, as GoToSocial's API does.
    /// </summary>
    public static InteractionRequestType Favorite { get; } = new(WireNames.FavoriteInteraction);

    /// <summary>
    /// Someone replied to the post (<c>reply</c>); the reply is <see cref="InteractionRequest.Reply"/>.
    /// </summary>
    public static InteractionRequestType Reply { get; } = new("reply");

    /// <summary>Someone reblogged (boosted) the post (<c>reblog</c>).</summary>
    public static InteractionRequestType Reblog { get; } = new("reblog");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static InteractionRequestType IOpenEnum<InteractionRequestType>.FromValue(string value) => new(value);
}
