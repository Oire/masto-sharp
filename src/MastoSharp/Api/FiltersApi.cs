using System.Runtime.CompilerServices;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Filters v2: the user's filters, each with a title, the places it applies, what a client does
/// with a match, and the keywords and statuses it matches. Reached through
/// <see cref="MastodonClient.Filters"/>. Mastodon 4.0 (<see cref="ServerFeature.FiltersV2"/>); on
/// a server without them, <see cref="MastodonClient.LegacyFilters"/> has the older kind.
/// </summary>
/// <remarks>
/// The server applies these filters itself: a status a filter matches comes with a
/// <see cref="FilterResult"/> in its <see cref="Status.Filtered"/>, from which the client shows a
/// warning or hides the status, as <see cref="Filter.FilterAction"/> says. A
/// <see cref="FiltersChangedEvent"/> on the stream means the filters changed, in this client or
/// another: call <see cref="GetAllAsync"/> again, and reload the timelines they apply to.
/// </remarks>
public sealed class FiltersApi {
    private const string FiltersPath = "/api/v2/filters";

    private readonly MastodonClient client;

    internal FiltersApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets all of the user's filters, with their keywords and statuses
    /// (<c>GET /api/v2/filters</c>). Call it again on a <see cref="FiltersChangedEvent"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filters; empty when the user has none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">The server has no filters v2.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Filter>> GetAllAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            FiltersPath, query: null, MastodonJsonContext.Default.IReadOnlyListFilter, cancellationToken);

    /// <summary>
    /// Gets one of the user's filters, with its keywords and statuses
    /// (<c>GET /api/v2/filters/:id</c>).
    /// </summary>
    /// <param name="id">The filter's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filter.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Filter> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            $"{FiltersPath}/{Escape(id)}", query: null, MastodonJsonContext.Default.Filter, cancellationToken);

    /// <summary>
    /// Creates a filter (<c>POST /api/v2/filters</c>), with its keywords.
    /// </summary>
    /// <param name="parameters">
    /// The filter's title, contexts and settings, and its keywords; a setting left
    /// <see langword="null"/> gets the server's default.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new filter.</returns>
    /// <exception cref="ArgumentException">
    /// The title is empty or white space, there is no context or one without a value, the expiry
    /// is shorter than one second, or a keyword is null, has no word or phrase, or has an ID or
    /// <see cref="FilterKeywordParameters.Destroy"/>.
    /// </exception>
    /// <exception cref="MastodonValidationException">The server refused the filter.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Filter> CreateAsync(FilterParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(isNew: true, nameof(parameters));

        return client.Http.SendJsonAsync(
            HttpMethod.Post, FiltersPath, parameters.ToBody(), InternalJsonContext.Default.FilterBody,
            MastodonJsonContext.Default.Filter, cancellationToken);
    }

    /// <summary>
    /// Changes a filter (<c>PUT /api/v2/filters/:id</c>): its title, contexts and settings, and
    /// its keywords, added, changed or removed (<c>_destroy</c>) in the same request.
    /// </summary>
    /// <param name="id">The filter's ID.</param>
    /// <param name="parameters">
    /// What to change; a member left <see langword="null"/> stays as it is, and so does every
    /// keyword <see cref="FilterParameters.Keywords"/> does not name.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed filter.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty; the parameters change nothing; the title is empty or white
    /// space; the contexts are empty or one has no value; the expiry is shorter than one second;
    /// or a keyword is null, a new one has no word or phrase, or one to remove has no ID.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Filter> UpdateAsync(
        string id, FilterParameters parameters, CancellationToken cancellationToken = default) {
        var path = $"{FiltersPath}/{Escape(id)}";
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(isNew: false, nameof(parameters));

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, parameters.ToBody(), InternalJsonContext.Default.FilterBody,
            MastodonJsonContext.Default.Filter, cancellationToken);
    }

    /// <summary>
    /// Deletes a filter, with its keywords and statuses (<c>DELETE /api/v2/filters/:id</c>).
    /// </summary>
    /// <param name="id">The filter's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the filter is deleted.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, $"{FiltersPath}/{Escape(id)}", query: null, content: null, cancellationToken);

    /// <summary>
    /// Gets a filter's keywords (<c>GET /api/v2/filters/:filter_id/keywords</c>).
    /// </summary>
    /// <param name="filterId">The filter's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The keywords; empty when the filter has none.</returns>
    /// <exception cref="ArgumentException"><paramref name="filterId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<FilterKeyword>> GetKeywordsAsync(
        string filterId, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            $"{FiltersPath}/{Escape(filterId)}/keywords", query: null,
            MastodonJsonContext.Default.IReadOnlyListFilterKeyword, cancellationToken);

    /// <summary>
    /// Adds a keyword to a filter (<c>POST /api/v2/filters/:filter_id/keywords</c>).
    /// </summary>
    /// <param name="filterId">The filter's ID.</param>
    /// <param name="keyword">The word or phrase (<c>keyword</c>).</param>
    /// <param name="wholeWord">
    /// Whether the keyword matches only whole words (<c>whole_word</c>), or
    /// <see langword="null"/> (the default) to leave it to the server, which matches whole words
    /// on Mastodon.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new keyword.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="filterId"/> is empty, or <paramref name="keyword"/> is empty or white space.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonValidationException">The server refused the keyword.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<FilterKeyword> AddKeywordAsync(
        string filterId, string keyword, bool? wholeWord = null, CancellationToken cancellationToken = default) {
        var path = $"{FiltersPath}/{Escape(filterId)}/keywords";
        ArgumentException.ThrowIfNullOrWhiteSpace(keyword);

        return SendKeywordAsync(HttpMethod.Post, path, keyword, wholeWord, cancellationToken);
    }

    /// <summary>
    /// Gets one keyword of the user's filters (<c>GET /api/v2/filters/keywords/:id</c>).
    /// </summary>
    /// <param name="id">The keyword's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The keyword.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no keyword with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<FilterKeyword> GetKeywordAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            $"{FiltersPath}/keywords/{Escape(id)}", query: null, MastodonJsonContext.Default.FilterKeyword,
            cancellationToken);

    /// <summary>
    /// Changes a keyword of the user's filters (<c>PUT /api/v2/filters/keywords/:id</c>).
    /// </summary>
    /// <param name="id">The keyword's ID.</param>
    /// <param name="keyword">The word or phrase (<c>keyword</c>), which is always sent.</param>
    /// <param name="wholeWord">
    /// Whether the keyword matches only whole words (<c>whole_word</c>), or
    /// <see langword="null"/> (the default) to keep its setting.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed keyword.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or <paramref name="keyword"/> is empty or white space.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no keyword with that ID.</exception>
    /// <exception cref="MastodonValidationException">The server refused the change.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<FilterKeyword> UpdateKeywordAsync(
        string id, string keyword, bool? wholeWord = null, CancellationToken cancellationToken = default) {
        var path = $"{FiltersPath}/keywords/{Escape(id)}";
        ArgumentException.ThrowIfNullOrWhiteSpace(keyword);

        return SendKeywordAsync(HttpMethod.Put, path, keyword, wholeWord, cancellationToken);
    }

    /// <summary>
    /// Removes a keyword from its filter (<c>DELETE /api/v2/filters/keywords/:id</c>).
    /// </summary>
    /// <param name="id">The keyword's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the keyword is removed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no keyword with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteKeywordAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, $"{FiltersPath}/keywords/{Escape(id)}", query: null, content: null,
            cancellationToken);

    /// <summary>
    /// Gets the statuses a filter matches by their IDs (<c>GET /api/v2/filters/:filter_id/statuses</c>).
    /// </summary>
    /// <param name="filterId">The filter's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filter's statuses; empty when it has none.</returns>
    /// <exception cref="ArgumentException"><paramref name="filterId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<FilterStatus>> GetStatusesAsync(
        string filterId, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            $"{FiltersPath}/{Escape(filterId)}/statuses", query: null,
            MastodonJsonContext.Default.IReadOnlyListFilterStatus, cancellationToken);

    /// <summary>
    /// Adds a status to a filter, which then matches it whatever its text
    /// (<c>POST /api/v2/filters/:filter_id/statuses</c>).
    /// </summary>
    /// <param name="filterId">The filter's ID.</param>
    /// <param name="statusId">The status's ID (<c>status_id</c>).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The filter's new entry for the status.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="filterId"/> or <paramref name="statusId"/> is empty.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter with that ID.</exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the status, such as one the filter has already.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<FilterStatus> AddStatusAsync(
        string filterId, string statusId, CancellationToken cancellationToken = default) {
        var path = $"{FiltersPath}/{Escape(filterId)}/statuses";
        ArgumentException.ThrowIfNullOrEmpty(statusId);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, path, new FilterStatusBody { StatusId = statusId },
            InternalJsonContext.Default.FilterStatusBody, MastodonJsonContext.Default.FilterStatus, cancellationToken);
    }

    /// <summary>
    /// Gets one status entry of the user's filters (<c>GET /api/v2/filters/statuses/:id</c>).
    /// </summary>
    /// <param name="id">The entry's ID (<see cref="FilterStatus.Id"/>), not the status's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The entry.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter entry with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<FilterStatus> GetStatusAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            $"{FiltersPath}/statuses/{Escape(id)}", query: null, MastodonJsonContext.Default.FilterStatus,
            cancellationToken);

    /// <summary>
    /// Removes a status from its filter (<c>DELETE /api/v2/filters/statuses/:id</c>).
    /// </summary>
    /// <param name="id">The entry's ID (<see cref="FilterStatus.Id"/>), not the status's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the status is removed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no filter entry with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteStatusAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, $"{FiltersPath}/statuses/{Escape(id)}", query: null, content: null,
            cancellationToken);

    private Task<FilterKeyword> SendKeywordAsync(
        HttpMethod method, string path, string keyword, bool? wholeWord, CancellationToken cancellationToken) =>
        client.Http.SendJsonAsync(
            method, path, new FilterKeywordBody { Keyword = keyword, WholeWord = wholeWord },
            InternalJsonContext.Default.FilterKeywordBody, MastodonJsonContext.Default.FilterKeyword,
            cancellationToken);

    // The exception names the caller's parameter: id or filterId.
    private static string Escape(string value, [CallerArgumentExpression(nameof(value))] string? paramName = null) {
        ArgumentException.ThrowIfNullOrEmpty(value, paramName);

        return Uri.EscapeDataString(value);
    }
}
