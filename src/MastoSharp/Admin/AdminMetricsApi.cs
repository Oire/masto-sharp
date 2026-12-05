using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The figures behind the server's dashboard (<c>/api/v1/admin/dimensions</c>,
/// <c>/api/v1/admin/measures</c> and <c>/api/v1/admin/retention</c>), reached through
/// <see cref="AdminApi.Metrics"/>: qualitative data (the most used languages, apps and servers),
/// quantitative data over a period (new users, reports, interactions), and how well users who
/// signed up stay active. Mastodon 3.5 (<see cref="Servers.ServerFeature.AdminMetrics"/> and
/// <see cref="Servers.ServerFeature.AdminRetention"/>).
/// </summary>
/// <remarks>
/// Every method needs <see cref="Auth.OAuthScopes.AdminRead"/>, granted to a user whose role may
/// see the dashboard; a user without the permission gets a <see cref="MastodonForbiddenException"/>.
/// A period is given as dates and sent in ISO 8601 (<c>2026-11-01</c>), whatever the culture.
/// </remarks>
public sealed class AdminMetricsApi {
    private readonly MastodonClient client;

    internal AdminMetricsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets qualitative data about the server for a period (<c>POST /api/v1/admin/dimensions</c>),
    /// such as its most used languages. Needs <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="keys">
    /// Which data to read (<c>keys</c>); a key the server does not know is left out of the answer.
    /// </param>
    /// <param name="startAt">The period's first day (<c>start_at</c>).</param>
    /// <param name="endAt">The period's last day (<c>end_at</c>).</param>
    /// <param name="parameters">
    /// How many items, and the hashtag or the server the keys that need one are about, or
    /// <see langword="null"/> (the default) when no key needs either.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The data for each key the server knows, in the order of <paramref name="keys"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keys"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="keys"/> is empty or has a key without a value, or a key needs the
    /// <see cref="AdminDimensionParameters.TagId"/> or <see cref="AdminDimensionParameters.Domain"/>
    /// that <paramref name="parameters"/> does not give.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The user may not see the dashboard.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<AdminDimension>> GetDimensionsAsync(
        IReadOnlyList<AdminDimensionKey> keys, DateOnly startAt, DateOnly endAt,
        AdminDimensionParameters? parameters = null, CancellationToken cancellationToken = default) {
        CheckKeys(keys, key => key.Value);
        var tag = TagFor(
            keys, [AdminDimensionKey.TagServers, AdminDimensionKey.TagLanguages], parameters?.TagId,
            nameof(parameters));
        var domain = DomainFor(
            keys, [AdminDimensionKey.InstanceAccounts, AdminDimensionKey.InstanceLanguages], parameters?.Domain,
            nameof(parameters));

        var body = new AdminDimensionsBody {
            Keys = keys,
            StartAt = startAt,
            EndAt = endAt,
            Limit = parameters?.Limit,
            TagServers = keys.Contains(AdminDimensionKey.TagServers) ? tag : null,
            TagLanguages = keys.Contains(AdminDimensionKey.TagLanguages) ? tag : null,
            InstanceAccounts = keys.Contains(AdminDimensionKey.InstanceAccounts) ? domain : null,
            InstanceLanguages = keys.Contains(AdminDimensionKey.InstanceLanguages) ? domain : null,
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, "/api/v1/admin/dimensions", body, InternalJsonContext.Default.AdminDimensionsBody,
            MastodonJsonContext.Default.IReadOnlyListAdminDimension, cancellationToken);
    }

    /// <summary>
    /// Gets quantitative data about the server for a period, in total and for each day
    /// (<c>POST /api/v1/admin/measures</c>), such as its new users. Needs
    /// <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="keys">
    /// Which data to read (<c>keys</c>); a key the server does not know is left out of the answer.
    /// </param>
    /// <param name="startAt">The period's first day (<c>start_at</c>).</param>
    /// <param name="endAt">The period's last day (<c>end_at</c>).</param>
    /// <param name="parameters">
    /// The hashtag or the server the keys that need one are about, or <see langword="null"/> (the
    /// default) when no key needs either.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The data for each key the server knows, in the order of <paramref name="keys"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keys"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="keys"/> is empty or has a key without a value, or a key needs the
    /// <see cref="AdminMeasureParameters.TagId"/> or <see cref="AdminMeasureParameters.Domain"/> that
    /// <paramref name="parameters"/> does not give.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The user may not see the dashboard.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<AdminMeasure>> GetMeasuresAsync(
        IReadOnlyList<AdminMeasureKey> keys, DateOnly startAt, DateOnly endAt,
        AdminMeasureParameters? parameters = null, CancellationToken cancellationToken = default) {
        CheckKeys(keys, key => key.Value);
        var tag = TagFor(
            keys, [AdminMeasureKey.TagAccounts, AdminMeasureKey.TagUses, AdminMeasureKey.TagServers], parameters?.TagId,
            nameof(parameters));
        var domain = DomainFor(
            keys,
            [
                AdminMeasureKey.InstanceAccounts, AdminMeasureKey.InstanceMediaAttachments,
                AdminMeasureKey.InstanceReports, AdminMeasureKey.InstanceStatuses, AdminMeasureKey.InstanceFollows,
                AdminMeasureKey.InstanceFollowers,
            ],
            parameters?.Domain, nameof(parameters));

        var body = new AdminMeasuresBody {
            Keys = keys,
            StartAt = startAt,
            EndAt = endAt,
            TagAccounts = keys.Contains(AdminMeasureKey.TagAccounts) ? tag : null,
            TagUses = keys.Contains(AdminMeasureKey.TagUses) ? tag : null,
            TagServers = keys.Contains(AdminMeasureKey.TagServers) ? tag : null,
            InstanceAccounts = keys.Contains(AdminMeasureKey.InstanceAccounts) ? domain : null,
            InstanceMediaAttachments = keys.Contains(AdminMeasureKey.InstanceMediaAttachments) ? domain : null,
            InstanceReports = keys.Contains(AdminMeasureKey.InstanceReports) ? domain : null,
            InstanceStatuses = keys.Contains(AdminMeasureKey.InstanceStatuses) ? domain : null,
            InstanceFollows = keys.Contains(AdminMeasureKey.InstanceFollows) ? domain : null,
            InstanceFollowers = keys.Contains(AdminMeasureKey.InstanceFollowers) ? domain : null,
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, "/api/v1/admin/measures", body, InternalJsonContext.Default.AdminMeasuresBody,
            MastodonJsonContext.Default.IReadOnlyListAdminMeasure, cancellationToken);
    }

    /// <summary>
    /// Gets how well the users who signed up in each day or month of a period stayed active
    /// (<c>POST /api/v1/admin/retention</c>). Mastodon reads at most the last 31 days or 12 months
    /// of the period. Needs <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="startAt">The period's first day (<c>start_at</c>).</param>
    /// <param name="endAt">The period's last day (<c>end_at</c>).</param>
    /// <param name="frequency">
    /// How long each period is (<c>frequency</c>), or <see langword="null"/> (the default) for the
    /// server's default, <see cref="AdminCohortFrequency.Day"/>.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>One cohort for each day or month, the earliest first.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not see the dashboard.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<AdminCohort>> GetRetentionAsync(
        DateOnly startAt, DateOnly endAt, AdminCohortFrequency? frequency = null,
        CancellationToken cancellationToken = default) {
        var body = new AdminRetentionBody {
            StartAt = startAt,
            EndAt = endAt,
            Frequency = frequency is { Value: not null } ? frequency : null,
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, "/api/v1/admin/retention", body, InternalJsonContext.Default.AdminRetentionBody,
            MastodonJsonContext.Default.IReadOnlyListAdminCohort, cancellationToken);
    }

    private static void CheckKeys<TKey>(IReadOnlyList<TKey> keys, Func<TKey, string?> value) {
        ArgumentNullException.ThrowIfNull(keys);

        if (keys.Count == 0) {
            throw new ArgumentException("At least one key is needed.", nameof(keys));
        }

        if (keys.Any(key => string.IsNullOrEmpty(value(key)))) {
            throw new ArgumentException("A key has no value.", nameof(keys));
        }
    }

    // The ID goes under each key about a hashtag, which Mastodon refuses without one.
    private static AdminMetricsTagBody? TagFor<TKey>(
        IReadOnlyList<TKey> keys, TKey[] tagKeys, string? tagId, string paramName) {
        if (!keys.Any(tagKeys.Contains)) {
            return null;
        }

        return string.IsNullOrEmpty(tagId)
            ? throw new ArgumentException("A key about a hashtag needs the hashtag's ID.", paramName)
            : new AdminMetricsTagBody(tagId);
    }

    // The domain goes under each key about another server, which Mastodon refuses without one.
    private static AdminMetricsDomainBody? DomainFor<TKey>(
        IReadOnlyList<TKey> keys, TKey[] domainKeys, string? domain, string paramName) {
        if (!keys.Any(domainKeys.Contains)) {
            return null;
        }

        return string.IsNullOrEmpty(domain)
            ? throw new ArgumentException("A key about another server needs its domain.", paramName)
            : new AdminMetricsDomainBody(domain);
    }
}
