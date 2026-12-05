using System.Globalization;
using System.Net;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The server itself: its instance document, rules, custom emoji, published moderation, policies,
/// languages and activity. Every method here works without a token, except where a server keeps a
/// list to its users. Reached through <see cref="MastodonClient.Instance"/>.
/// </summary>
public sealed class InstanceApi {
    private const string InstancePath = "/api/v1/instance";

    private readonly MastodonClient client;

    internal InstanceApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the server's instance document (<c>GET /api/v2/instance</c>, Mastodon 4.0,
    /// <see cref="Servers.ServerFeature.InstanceV2"/>); on a server without it, the older document
    /// (<c>GET /api/v1/instance</c>), mapped into the same <see cref="Instance"/> where the fields
    /// exist.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The instance document.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public async Task<Instance> GetAsync(CancellationToken cancellationToken = default) {
        try {
            return await client.Http
                .GetAsync("/api/v2/instance", query: null, MastodonJsonContext.Default.Instance, cancellationToken)
                .ConfigureAwait(false);
        } catch (MastodonApiException exception)
            when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone) {
            var legacy = await client.Http
                .GetAsync(InstancePath, query: null, MastodonJsonContext.Default.LegacyInstance, cancellationToken)
                .ConfigureAwait(false);

            return legacy.ToInstance();
        }
    }

    /// <summary>
    /// Gets the server's older instance document as it is (<c>GET /api/v1/instance</c>), deprecated
    /// since Mastodon 4.0, with the fields <see cref="GetAsync"/> does not map (the totals, whether
    /// invites are on).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The older instance document.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<LegacyInstance> GetLegacyAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(InstancePath, query: null, MastodonJsonContext.Default.LegacyInstance, cancellationToken);

    /// <summary>Gets the server's custom emoji (<c>GET /api/v1/custom_emojis</c>).</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The custom emoji, in the server's order.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<CustomEmoji>> GetCustomEmojisAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            "/api/v1/custom_emojis", query: null, MastodonJsonContext.Default.IReadOnlyListCustomEmoji,
            cancellationToken);

    /// <summary>Gets the server's rules (<c>GET /api/v1/instance/rules</c>). Mastodon 3.4.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The rules, in the server's order.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<InstanceRule>> GetRulesAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/rules", query: null, MastodonJsonContext.Default.IReadOnlyListInstanceRule,
            cancellationToken);

    /// <summary>
    /// Gets the servers this server blocks, as it publishes them (<c>GET /api/v1/instance/domain_blocks</c>).
    /// Mastodon 4.0.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The blocked servers.</returns>
    /// <exception cref="MastodonUnauthorizedException">
    /// The server shows the list only to its users, and the client has no token.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The server shows the list to no one.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<DomainBlock>> GetDomainBlocksAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/domain_blocks", query: null, MastodonJsonContext.Default.IReadOnlyListDomainBlock,
            cancellationToken);

    /// <summary>
    /// Gets the server's extended description, its about page (<c>GET /api/v1/instance/extended_description</c>).
    /// Mastodon 4.0.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The extended description.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<ExtendedDescription> GetExtendedDescriptionAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/extended_description", query: null, MastodonJsonContext.Default.ExtendedDescription,
            cancellationToken);

    /// <summary>Gets the server's privacy policy (<c>GET /api/v1/instance/privacy_policy</c>). Mastodon 4.0.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The privacy policy.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<PrivacyPolicy> GetPrivacyPolicyAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/privacy_policy", query: null, MastodonJsonContext.Default.PrivacyPolicy,
            cancellationToken);

    /// <summary>
    /// Gets the server's terms of service (<c>GET /api/v1/instance/terms_of_service</c>), or the
    /// version in effect from a given day (<c>GET /api/v1/instance/terms_of_service/:date</c>).
    /// Mastodon 4.4.
    /// </summary>
    /// <param name="effectiveDate">
    /// The day a version took or takes effect (<see cref="TermsOfService.EffectiveDate"/>,
    /// <see cref="TermsOfService.SucceededBy"/>), or <see langword="null"/> (the default) for the
    /// current terms.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The terms of service.</returns>
    /// <exception cref="MastodonNotFoundException">
    /// The server has no terms of service, or none from that day.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<TermsOfService> GetTermsOfServiceAsync(
        DateOnly? effectiveDate = null, CancellationToken cancellationToken = default) {
        var path = InstancePath + "/terms_of_service";

        if (effectiveDate is { } date) {
            path += "/" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return client.Http.GetAsync(path, query: null, MastodonJsonContext.Default.TermsOfService, cancellationToken);
    }

    /// <summary>
    /// Gets the languages the server translates posts from, each with the languages it translates
    /// them into (<c>GET /api/v1/instance/translation_languages</c>). Mastodon 4.2
    /// (<see cref="Servers.ServerFeature.Translation"/>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The language pairs, empty when the server does not translate.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public async Task<IReadOnlyList<TranslationLanguage>> GetTranslationLanguagesAsync(
        CancellationToken cancellationToken = default) {
        var pairs = await client.Http
            .GetAsync(
                InstancePath + "/translation_languages", query: null,
                InternalJsonContext.Default.DictionaryStringStringArray, cancellationToken)
            .ConfigureAwait(false);

        return [.. pairs.Select(pair => new TranslationLanguage { Source = pair.Key, Targets = pair.Value ?? [] })];
    }

    /// <summary>
    /// Gets the languages the server knows, with their names (<c>GET /api/v1/instance/languages</c>).
    /// Mastodon 4.0.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The languages.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<InstanceLanguage>> GetLanguagesAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/languages", query: null, MastodonJsonContext.Default.IReadOnlyListInstanceLanguage,
            cancellationToken);

    /// <summary>Gets the domains of the servers this server knows (<c>GET /api/v1/instance/peers</c>).</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The domains.</returns>
    /// <exception cref="MastodonUnauthorizedException">
    /// The server shows the list only to its users, and the client has no token.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The server does not publish the list.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<string>> GetPeersAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/peers", query: null, MastodonJsonContext.Default.IReadOnlyListString, cancellationToken);

    /// <summary>
    /// Gets the server's activity in each of the past twelve weeks or so (<c>GET /api/v1/instance/activity</c>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The weeks, newest first.</returns>
    /// <exception cref="MastodonUnauthorizedException">
    /// The server shows its activity only to its users, and the client has no token.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The server does not publish its activity.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<InstanceActivity>> GetActivityAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            InstancePath + "/activity", query: null, MastodonJsonContext.Default.IReadOnlyListInstanceActivity,
            cancellationToken);

    /// <summary>
    /// Gets a post's oEmbed preview, for embedding it in a web page (<c>GET /api/oembed</c>).
    /// </summary>
    /// <param name="url">The post's address.</param>
    /// <param name="maxWidth">
    /// The width of the embedded frame, in pixels, or <see langword="null"/> for the server's (400).
    /// </param>
    /// <param name="maxHeight">The height of the embedded frame, in pixels, or <see langword="null"/> for none.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The preview.</returns>
    /// <exception cref="MastodonNotFoundException">The server has no such post.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<OEmbed> GetOEmbedAsync(
        string url, int? maxWidth = null, int? maxHeight = null, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        // oEmbed's own names, which are not snake_case.
        var query = new QueryBuilder()
            .Add(nameof(url), url)
            .Add("maxwidth", maxWidth)
            .Add("maxheight", maxHeight);

        return client.Http.GetAsync("/api/oembed", query, MastodonJsonContext.Default.OEmbed, cancellationToken);
    }

    /// <summary>
    /// Checks that the server's web process answers and reaches its database and cache
    /// (<c>GET /health</c>). Mastodon 3.0.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// <see langword="true"/> when the server answers that it is healthy; <see langword="false"/>
    /// when it answers with an error status.
    /// </returns>
    /// <exception cref="MastodonConnectionException">The server did not answer.</exception>
    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default) {
        try {
            await client.Http.SendAsync(HttpMethod.Get, "/health", query: null, content: null, cancellationToken)
                .ConfigureAwait(false);

            return true;
        } catch (MastodonApiException) {
            return false;
        }
    }
}
