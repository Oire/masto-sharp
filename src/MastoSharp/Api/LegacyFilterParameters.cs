using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A v1 filter's phrase and settings, for <see cref="LegacyFiltersApi.CreateAsync"/> and
/// <see cref="LegacyFiltersApi.UpdateAsync"/>. The phrase and the contexts are always sent; a
/// setting left <see langword="null"/> is not, so a new filter gets the server's default and a
/// filter being changed keeps what it has.
/// </summary>
public sealed record LegacyFilterParameters {
    /// <summary>Gets the word or phrase the filter matches (<c>phrase</c>).</summary>
    public required string Phrase { get; init; }

    /// <summary>Gets where the filter applies (<c>context</c>), at least one place.</summary>
    public required IReadOnlyList<FilterContext> Context { get; init; }

    /// <summary>
    /// Gets whether the server drops the statuses the filter matches from the home timeline and
    /// the notifications (<c>irreversible</c>), or <see langword="null"/> (the default) to leave
    /// it to the server, which does not for a new filter, or to keep a changed filter's setting.
    /// </summary>
    public bool? Irreversible { get; init; }

    /// <summary>
    /// Gets whether the phrase matches only whole words (<c>whole_word</c>), or
    /// <see langword="null"/> (the default) to leave it to the server, or to keep a changed
    /// filter's setting.
    /// </summary>
    public bool? WholeWord { get; init; }

    /// <summary>
    /// Gets how long from now the filter applies (<c>expires_in</c>, sent in whole seconds, a
    /// fraction of a second dropped), or <see langword="null"/> (the default) for a new filter
    /// that does not expire, or to keep a changed filter's expiry.
    /// <see cref="Timeout.InfiniteTimeSpan"/> makes the filter not expire, which removes a changed
    /// filter's expiry. Anything else is at least one second.
    /// </summary>
    public TimeSpan? ExpiresIn { get; init; }

    internal void Validate(string paramName) {
        if (string.IsNullOrWhiteSpace(Phrase)) {
            throw new ArgumentException("A filter needs a phrase.", paramName);
        }

        if (Context is not { Count: > 0 }) {
            throw new ArgumentException("A filter applies in at least one context.", paramName);
        }

        if (Context.Any(context => context.Value is null)) {
            throw new ArgumentException("A filter context has no value.", paramName);
        }

        FilterExpiry.Validate(ExpiresIn, paramName);
    }

    internal LegacyFilterBody ToBody() => new() {
        Phrase = Phrase,
        Context = Context,
        Irreversible = Irreversible,
        WholeWord = WholeWord,
        ExpiresIn = FilterExpiry.ToJson(ExpiresIn),
    };
}
