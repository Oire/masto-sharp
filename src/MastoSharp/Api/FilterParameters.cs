using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A filter's title, settings and keywords, for <see cref="FiltersApi.CreateAsync"/> and
/// <see cref="FiltersApi.UpdateAsync"/>. A member left <see langword="null"/> is not sent: a new
/// filter gets the server's default, and a filter being changed keeps what it has. A new filter
/// needs a <see cref="Title"/> and a <see cref="Context"/>.
/// </summary>
public sealed record FilterParameters {
    /// <summary>
    /// Gets the filter's name, which a warning shows (<c>title</c>), or <see langword="null"/>
    /// (the default) to keep a changed filter's. A new filter needs one.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Gets where the filter applies (<c>context</c>), at least one place, or
    /// <see langword="null"/> (the default) to keep a changed filter's. A new filter needs it.
    /// </summary>
    public IReadOnlyList<FilterContext>? Context { get; init; }

    /// <summary>
    /// Gets what a client does with a status the filter matches (<c>filter_action</c>), or
    /// <see langword="null"/> (the default) to leave it to the server, which gives a new filter
    /// <see cref="FilterAction.Warn"/>, or to keep a changed filter's.
    /// <see cref="FilterAction.Blur"/> needs Mastodon 4.4
    /// (<see cref="Servers.ServerFeature.FilterBlur"/>).
    /// </summary>
    public FilterAction? Action { get; init; }

    /// <summary>
    /// Gets how long from now the filter applies (<c>expires_in</c>, sent in whole seconds, a
    /// fraction of a second dropped), or <see langword="null"/> (the default) for a new filter
    /// that does not expire, or to keep a changed filter's expiry.
    /// <see cref="Timeout.InfiniteTimeSpan"/> makes the filter not expire, which removes a changed
    /// filter's expiry. Anything else is at least one second.
    /// </summary>
    public TimeSpan? ExpiresIn { get; init; }

    /// <summary>
    /// Gets the keywords to add, change or remove (<c>keywords_attributes</c>), or
    /// <see langword="null"/> (the default) for none. The keywords a changed filter has and this
    /// list does not name stay as they are. A new filter's keywords are all new: none has an
    /// <see cref="FilterKeywordParameters.Id"/> or <see cref="FilterKeywordParameters.Destroy"/>.
    /// </summary>
    public IReadOnlyList<FilterKeywordParameters>? Keywords { get; init; }

    internal void Validate(bool isNew, string paramName) {
        if (isNew ? string.IsNullOrWhiteSpace(Title) : Title is not null && string.IsNullOrWhiteSpace(Title)) {
            throw new ArgumentException("A filter needs a title.", paramName);
        }

        if (isNew ? Context is not { Count: > 0 } : Context is { Count: 0 }) {
            throw new ArgumentException("A filter applies in at least one context.", paramName);
        }

        if (Context is not null && Context.Any(context => context.Value is null)) {
            throw new ArgumentException("A filter context has no value.", paramName);
        }

        FilterExpiry.Validate(ExpiresIn, paramName);

        foreach (var keyword in Keywords ?? []) {
            ValidateKeyword(keyword, isNew, paramName);
        }

        if (!isNew && Title is null && Context is null && Action is not { Value: not null }
            && ExpiresIn is null && Keywords is not { Count: > 0 }) {
            throw new ArgumentException("The filter parameters change nothing.", paramName);
        }
    }

    internal FilterBody ToBody() => new() {
        Title = Title,
        Context = Context,
        FilterAction = Action is { Value: not null } ? Action : null,
        ExpiresIn = FilterExpiry.ToJson(ExpiresIn),
        KeywordsAttributes = Keywords is { Count: > 0 } ? [.. Keywords.Select(keyword => keyword.ToBody())] : null,
    };

    private static void ValidateKeyword(FilterKeywordParameters? keyword, bool isNew, string paramName) {
        if (keyword is null) {
            throw new ArgumentException("A filter keyword is null.", paramName);
        }

        if (keyword.Id is null) {
            if (keyword.Destroy) {
                throw new ArgumentException("A keyword to remove needs its ID.", paramName);
            }

            if (string.IsNullOrWhiteSpace(keyword.Keyword)) {
                throw new ArgumentException("A new filter keyword needs a word or phrase.", paramName);
            }

            return;
        }

        if (isNew) {
            throw new ArgumentException("A new filter's keywords are all new, without an ID.", paramName);
        }

        if (keyword.Id.Length == 0) {
            throw new ArgumentException("A filter keyword's ID is empty.", paramName);
        }

        if (keyword.Keyword is not null && string.IsNullOrWhiteSpace(keyword.Keyword)) {
            throw new ArgumentException("A filter keyword's word or phrase is empty.", paramName);
        }
    }
}
