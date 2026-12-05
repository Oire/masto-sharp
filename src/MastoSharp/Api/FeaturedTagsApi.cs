using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The hashtags the user features on their profile, featuring one and removing one, and the
/// hashtags the server suggests featuring. Mastodon 3.0 (<see cref="ServerFeature.FeaturedTags"/>).
/// Reached through <see cref="MastodonClient.FeaturedTags"/>. Another account's featured
/// hashtags are <see cref="AccountsApi.GetFeaturedTagsAsync"/>.
/// </summary>
/// <remarks>
/// On Mastodon 4.4 and later (<see cref="ServerFeature.FeatureTagsByName"/>),
/// <see cref="TagsApi.FeatureAsync"/> and <see cref="TagsApi.UnfeatureAsync"/> do the same by
/// the hashtag's name, without the featured tag's ID.
/// </remarks>
public sealed class FeaturedTagsApi {
    private const string FeaturedTagsPath = "/api/v1/featured_tags";

    private readonly MastodonClient client;

    internal FeaturedTagsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the hashtags the user features on their profile (<c>GET /api/v1/featured_tags</c>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The featured hashtags; empty when the user features none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<FeaturedTag>> GetAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            FeaturedTagsPath, query: null, MastodonJsonContext.Default.IReadOnlyListFeaturedTag, cancellationToken);

    /// <summary>
    /// Features a hashtag on the user's profile (<c>POST /api/v1/featured_tags</c>).
    /// </summary>
    /// <param name="name">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The featured tag, whose <see cref="FeaturedTag.Id"/> <see cref="DeleteAsync"/> takes. It
    /// is not the hashtag's own ID.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="name"/> is empty, white space or a lone <c>#</c>.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonValidationException">
    /// The name is not a valid hashtag (such as one of digits alone), or the user already features
    /// as many hashtags as the server allows.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<FeaturedTag> CreateAsync(string name, CancellationToken cancellationToken = default) {
        var content = MastodonHttp.CreateJsonContent(
            new FeaturedTagBody { Name = TagsApi.NormalizeName(name) }, InternalJsonContext.Default.FeaturedTagBody);

        return client.Http.SendAsync(
            HttpMethod.Post, FeaturedTagsPath, query: null, content, MastodonJsonContext.Default.FeaturedTag,
            cancellationToken);
    }

    /// <summary>
    /// Stops featuring a hashtag on the user's profile (<c>DELETE /api/v1/featured_tags/:id</c>).
    /// </summary>
    /// <param name="id">
    /// The featured tag's ID (<see cref="FeaturedTag.Id"/>), not the hashtag's own.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the hashtag is no longer featured.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">The user features no hashtag with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DeleteAsync(string id, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return client.Http.SendAsync(
            HttpMethod.Delete, $"{FeaturedTagsPath}/{Uri.EscapeDataString(id)}", query: null, content: null,
            cancellationToken);
    }

    /// <summary>
    /// Gets the hashtags the server suggests the user feature
    /// (<c>GET /api/v1/featured_tags/suggestions</c>): up to 10 the user used recently and does
    /// not feature yet.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The suggested hashtags; empty when there is none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Tag>> GetSuggestionsAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            FeaturedTagsPath + "/suggestions", query: null, MastodonJsonContext.Default.IReadOnlyListTag,
            cancellationToken);
}
