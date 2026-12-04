using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Hashtags: reading one, following and unfollowing it, the hashtags the user follows, and
/// featuring one on the user's profile by its name. Reached through <see cref="MastodonClient.Tags"/>.
/// Following needs Mastodon 4.0 (<see cref="ServerFeature.FollowedTags"/>); a hashtag's timeline
/// is <see cref="TimelinesApi.GetHashtagAsync"/>.
/// </summary>
/// <remarks>
/// Every method takes the hashtag's name, without the <c>#</c> (a leading <c>#</c> is removed),
/// in any case: the server matches names regardless of case.
/// </remarks>
public sealed class TagsApi {
    private const string TagsPath = "/api/v1/tags";

    private readonly MastodonClient client;

    internal TagsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a hashtag (<c>GET /api/v1/tags/:name</c>), with its recent use and, for a signed-in
    /// user, whether the user follows and features it. Mastodon 4.0
    /// (<see cref="ServerFeature.FollowedTags"/>).
    /// </summary>
    /// <param name="name">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The hashtag. <see cref="Tag.Following"/> and <see cref="Tag.Featuring"/> are
    /// <see langword="null"/> on an anonymous client.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, white space or a lone <c>#</c>.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">
    /// The name is not a valid hashtag, such as one with a space.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Tag> GetAsync(string name, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(TagPath(name), query: null, MastodonJsonContext.Default.Tag, cancellationToken);

    /// <summary>
    /// Follows a hashtag (<c>POST /api/v1/tags/:name/follow</c>): its public posts come into the
    /// user's home timeline. Mastodon 4.0 (<see cref="ServerFeature.FollowedTags"/>). Following a
    /// hashtag already followed succeeds on Mastodon 4.1 and later.
    /// </summary>
    /// <param name="name">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag, with <see cref="Tag.Following"/> set.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, white space or a lone <c>#</c>.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The name is not a valid hashtag, such as one with a space.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// Before Mastodon 4.1, the user already follows the hashtag.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Tag> FollowAsync(string name, CancellationToken cancellationToken = default) =>
        PostAsync(name, "follow", cancellationToken);

    /// <summary>
    /// Unfollows a hashtag (<c>POST /api/v1/tags/:name/unfollow</c>). Mastodon 4.0
    /// (<see cref="ServerFeature.FollowedTags"/>). Unfollowing a hashtag that is not followed
    /// succeeds.
    /// </summary>
    /// <param name="name">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag, with <see cref="Tag.Following"/> cleared.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, white space or a lone <c>#</c>.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The name is not a valid hashtag, such as one with a space.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Tag> UnfollowAsync(string name, CancellationToken cancellationToken = default) =>
        PostAsync(name, "unfollow", cancellationToken);

    /// <summary>
    /// Gets a page of the hashtags the user follows (<c>GET /api/v1/followed_tags</c>). Mastodon
    /// 4.0 (<see cref="ServerFeature.FollowedTags"/>); paged by the <c>Link</c> header from 4.1.
    /// </summary>
    /// <remarks>
    /// The pages go by the follows' own IDs, which the server does not show (each
    /// <see cref="Tag.Id"/> is the hashtag's): take the next page from <see cref="Page{T}.Next"/>.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 100
    /// hashtags by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of hashtags; empty when the user follows none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Tag>> GetFollowedAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            "/api/v1/followed_tags", query, MastodonJsonContext.Default.IReadOnlyListTag, cancellationToken);
    }

    /// <summary>
    /// Features a hashtag on the user's profile by its name (<c>POST /api/v1/tags/:name/feature</c>).
    /// Mastodon 4.4 (<see cref="ServerFeature.FeatureTagsByName"/>); before it, and on servers
    /// without it, <see cref="FeaturedTagsApi.CreateAsync"/>. Featuring a hashtag already
    /// featured succeeds.
    /// </summary>
    /// <param name="name">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag, with <see cref="Tag.Featuring"/> set.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, white space or a lone <c>#</c>.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The name is not a valid hashtag, such as one with a space.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The user already features as many hashtags as the server allows.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Tag> FeatureAsync(string name, CancellationToken cancellationToken = default) =>
        PostAsync(name, "feature", cancellationToken);

    /// <summary>
    /// Stops featuring a hashtag on the user's profile, by its name
    /// (<c>POST /api/v1/tags/:name/unfeature</c>). Mastodon 4.4
    /// (<see cref="ServerFeature.FeatureTagsByName"/>); before it, and on servers without it,
    /// <see cref="FeaturedTagsApi.DeleteAsync"/>.
    /// </summary>
    /// <param name="name">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag, with <see cref="Tag.Featuring"/> cleared.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, white space or a lone <c>#</c>.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The name is not a valid hashtag, such as one with a space.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Tag> UnfeatureAsync(string name, CancellationToken cancellationToken = default) =>
        PostAsync(name, "unfeature", cancellationToken);

    /// <summary>
    /// Removes a leading <c>#</c> from a hashtag's name, refusing a name left empty. The
    /// exception names the caller's parameter, <c>name</c> in every method that calls it.
    /// </summary>
    internal static string NormalizeName(string name) {
        ArgumentNullException.ThrowIfNull(name);

        var normalized = name.StartsWith('#') ? name[1..] : name;
        ArgumentException.ThrowIfNullOrWhiteSpace(normalized, nameof(name));

        return normalized;
    }

    private static string TagPath(string name) => $"{TagsPath}/{Uri.EscapeDataString(NormalizeName(name))}";

    private Task<Tag> PostAsync(string name, string action, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, $"{TagPath(name)}/{action}", query: null, content: null,
            MastodonJsonContext.Default.Tag, cancellationToken);
}
