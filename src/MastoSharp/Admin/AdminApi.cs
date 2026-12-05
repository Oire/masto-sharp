namespace Oire.MastoSharp.Admin;

/// <summary>
/// The moderation (admin) API, for the server's moderators and administrators, reached through
/// <see cref="MastodonClient.Admin"/>. Each group needs a token with its <c>admin:</c> scope
/// (<see cref="Auth.OAuthScopes.AdminRead"/>, <see cref="Auth.OAuthScopes.AdminWrite"/> or a
/// narrower one), granted to a user whose role has the permission; a user without it gets a
/// <see cref="MastodonForbiddenException"/>.
/// </summary>
public sealed class AdminApi {
    internal AdminApi(MastodonClient client) {
        Accounts = new AdminAccountsApi(client);
        Reports = new AdminReportsApi(client);
        DomainBlocks = new AdminDomainBlocksApi(client);
        DomainAllows = new AdminDomainAllowsApi(client);
        EmailDomainBlocks = new AdminEmailDomainBlocksApi(client);
        IpBlocks = new AdminIpBlocksApi(client);
        CanonicalEmailBlocks = new AdminCanonicalEmailBlocksApi(client);
        Trends = new AdminTrendsApi(client);
        Tags = new AdminTagsApi(client);
        Metrics = new AdminMetricsApi(client);
        ServerChecks = new AdminServerChecksApi(client);
    }

    /// <summary>
    /// Gets the admin accounts API: the server's accounts as moderators see them, approving and
    /// rejecting sign-ups, acting against an account and undoing it. Mastodon 2.9.1
    /// (<see cref="Servers.ServerFeature.AdminAccounts"/>).
    /// </summary>
    public AdminAccountsApi Accounts { get; }

    /// <summary>
    /// Gets the admin reports API: the reports filed with the server, assigning, resolving and
    /// reopening them. Mastodon 2.9.1 (<see cref="Servers.ServerFeature.AdminReports"/>).
    /// </summary>
    public AdminReportsApi Reports { get; }

    /// <summary>
    /// Gets the admin domain blocks API: the domains the server limits or refuses to federate
    /// with. Mastodon 4.0 (<see cref="Servers.ServerFeature.AdminDomainBlocks"/>).
    /// </summary>
    public AdminDomainBlocksApi DomainBlocks { get; }

    /// <summary>
    /// Gets the admin domain allows API: the domains a server in limited federation mode federates
    /// with. Mastodon 4.0 (<see cref="Servers.ServerFeature.AdminDomainAllows"/>).
    /// </summary>
    public AdminDomainAllowsApi DomainAllows { get; }

    /// <summary>
    /// Gets the admin e-mail domain blocks API: the e-mail domains no one may sign up with.
    /// Mastodon 4.0 (<see cref="Servers.ServerFeature.AdminEmailDomainBlocks"/>).
    /// </summary>
    public AdminEmailDomainBlocksApi EmailDomainBlocks { get; }

    /// <summary>
    /// Gets the admin IP blocks API: the ranges of IP addresses whose sign-ups, or all access, the
    /// server limits. Mastodon 4.0 (<see cref="Servers.ServerFeature.AdminIpBlocks"/>).
    /// </summary>
    public AdminIpBlocksApi IpBlocks { get; }

    /// <summary>
    /// Gets the admin canonical e-mail blocks API: the e-mail addresses no one may sign up with,
    /// kept as hashes. Mastodon 4.0 (<see cref="Servers.ServerFeature.AdminCanonicalEmailBlocks"/>).
    /// </summary>
    public AdminCanonicalEmailBlocksApi CanonicalEmailBlocks { get; }

    /// <summary>
    /// Gets the admin trends API: the trending links, statuses and hashtags as moderators review
    /// them. Mastodon 3.5 (<see cref="Servers.ServerFeature.AdminTrends"/>); allowing and refusing,
    /// Mastodon 4.2 (<see cref="Servers.ServerFeature.AdminTrendsReview"/>).
    /// </summary>
    public AdminTrendsApi Trends { get; }

    /// <summary>
    /// Gets the admin hashtags API: whether each hashtag may trend, link and be listed. Mastodon
    /// 4.2 (<see cref="Servers.ServerFeature.AdminTags"/>).
    /// </summary>
    public AdminTagsApi Tags { get; }

    /// <summary>
    /// Gets the admin metrics API: the dimensions, measures and retention behind the server's
    /// dashboard. Mastodon 3.5 (<see cref="Servers.ServerFeature.AdminMetrics"/> and
    /// <see cref="Servers.ServerFeature.AdminRetention"/>).
    /// </summary>
    public AdminMetricsApi Metrics { get; }

    /// <summary>
    /// Gets the admin server checks API: the checks the server runs on its own setup. Mastodon 5.0
    /// (<see cref="Servers.ServerFeature.AdminServerChecks"/>).
    /// </summary>
    public AdminServerChecksApi ServerChecks { get; }
}
