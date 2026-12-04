namespace Oire.MastoSharp.Models;

/// <summary>
/// An account the server suggests the user follow, and why
/// (<see cref="Api.SuggestionsApi.GetAsync"/>). Mastodon 3.4.
/// </summary>
public sealed record AccountSuggestion {
    /// <summary>
    /// Gets the one reason Mastodon gave before 4.3 (<c>staff</c>, <c>past_interactions</c> or
    /// <c>global</c>); deprecated in favor of <see cref="Sources"/>. Its value is
    /// <see langword="null"/> when the server sent none.
    /// </summary>
    public AccountSuggestionSource Source { get; init; }

    /// <summary>
    /// Gets every reason the account is suggested. Mastodon 4.3; empty when the server sent none.
    /// </summary>
    public IReadOnlyList<AccountSuggestionSource> Sources { get; init => field = value ?? []; } = [];

    /// <summary>Gets the suggested account.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();
}
