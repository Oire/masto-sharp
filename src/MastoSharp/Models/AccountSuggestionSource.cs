using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Why the server suggests an account (<see cref="AccountSuggestion.Sources"/>, and the
/// deprecated <see cref="AccountSuggestion.Source"/>). An open set: a value the library does not
/// know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>friends_of_friends</c>, or <see langword="null"/> when the server
/// sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<AccountSuggestionSource>))]
public readonly record struct AccountSuggestionSource(string? Value): IOpenEnum<AccountSuggestionSource> {
    /// <summary>The server's moderators feature the account (in <see cref="AccountSuggestion.Sources"/>).</summary>
    public static AccountSuggestionSource Featured { get; } = new("featured");

    /// <summary>The account has many active local followers (in <see cref="AccountSuggestion.Sources"/>).</summary>
    public static AccountSuggestionSource MostFollowed { get; } = new("most_followed");

    /// <summary>
    /// The account got many interactions from local accounts lately (in
    /// <see cref="AccountSuggestion.Sources"/>).
    /// </summary>
    public static AccountSuggestionSource MostInteractions { get; } = new("most_interactions");

    /// <summary>
    /// The account is like the ones the user followed lately (in
    /// <see cref="AccountSuggestion.Sources"/>).
    /// </summary>
    public static AccountSuggestionSource SimilarToRecentlyFollowed { get; } = new("similar_to_recently_followed");

    /// <summary>
    /// Accounts the user follows follow the account (in <see cref="AccountSuggestion.Sources"/>).
    /// </summary>
    public static AccountSuggestionSource FriendsOfFriends { get; } = new("friends_of_friends");

    /// <summary>
    /// Chosen by the server's moderators (in the deprecated <see cref="AccountSuggestion.Source"/>).
    /// </summary>
    public static AccountSuggestionSource Staff { get; } = new("staff");

    /// <summary>
    /// The user interacted with the account before (in the deprecated
    /// <see cref="AccountSuggestion.Source"/>).
    /// </summary>
    public static AccountSuggestionSource PastInteractions { get; } = new("past_interactions");

    /// <summary>
    /// The account is popular across the server (in the deprecated
    /// <see cref="AccountSuggestion.Source"/>).
    /// </summary>
    public static AccountSuggestionSource Global { get; } = new("global");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AccountSuggestionSource IOpenEnum<AccountSuggestionSource>.FromValue(string value) => new(value);
}
