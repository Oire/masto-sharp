using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Accounts: the signed-in user's own account, other accounts, their followers and the accounts
/// they follow, the relationships between them and the user (following, blocking, muting,
/// featuring, a private note), and registering a new account. Reached through
/// <see cref="MastodonClient.Accounts"/>.
/// </summary>
public sealed class AccountsApi {
    private const string AccountsPath = "/api/v1/accounts";

    private readonly MastodonClient client;

    internal AccountsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the signed-in user's own account (<c>GET /api/v1/accounts/verify_credentials</c>),
    /// which also checks that the token works.
    /// </summary>
    /// <param name="allowNonfunctional">
    /// Whether to return an account that cannot use the API yet (its e-mail not confirmed, or not
    /// approved) instead of refusing it (<c>allow_nonfunctional</c>, sent only when
    /// <see langword="true"/>); its <see cref="CredentialAccount.State"/> then says what the user
    /// must do. Mastodon 5.0 (<see cref="Servers.ServerFeature.AccountState"/>); other servers
    /// ignore it.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user's account.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is missing, expired or revoked.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<CredentialAccount> VerifyCredentialsAsync(
        bool allowNonfunctional = false, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder().Add(nameof(allowNonfunctional), allowNonfunctional ? true : null);

        return client.Http.GetAsync(
            "/api/v1/accounts/verify_credentials", query, MastodonJsonContext.Default.CredentialAccount,
            cancellationToken);
    }

    /// <summary>
    /// Changes the user's own account (<c>PATCH /api/v1/accounts/update_credentials</c>): the
    /// profile, its images and settings, and the posting defaults. Only the members given are
    /// sent. As a multipart form when an image is given, within
    /// <see cref="MastodonClientOptions.UploadTimeout"/>; otherwise as JSON.
    /// </summary>
    /// <remarks>
    /// Every server takes this method. On Mastodon 4.6 and later, <see cref="ProfileApi"/> reads
    /// and changes the profile on its own, with the profile's tabs too.
    /// </remarks>
    /// <param name="parameters">The changes.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user's account, changed.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> changes nothing, has an image with an unreadable stream, an
    /// empty file name or a media type that is not one, or has a field or an attribution domain
    /// that is null.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused a change, such as a field over its length limit or an image it does not
    /// take, with each field's details.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<CredentialAccount> UpdateCredentialsAsync(
        UpdateCredentialsParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        if (parameters.IsEmpty) {
            throw new ArgumentException("Give at least one change to the account.", nameof(parameters));
        }

        ProfileContent.Validate(
            parameters.Avatar, parameters.Header, parameters.Fields, parameters.AttributionDomains, nameof(parameters));

        var hasImage = parameters.Avatar is not null || parameters.Header is not null;
        var content = ProfileContent.Create(
            parameters.ToBody(), InternalJsonContext.Default.UpdateCredentialsBody, parameters.Avatar,
            parameters.Header);

        return client.Http.SendAsync(
            HttpMethod.Patch, AccountsPath + "/update_credentials", query: null, content,
            MastodonJsonContext.Default.CredentialAccount, cancellationToken,
            hasImage ? client.Options.UploadTimeout : null);
    }

    /// <summary>
    /// Gets the preferences the user set in their account settings (<c>GET /api/v1/preferences</c>),
    /// which every client is meant to follow: the posting defaults, and how to show media and
    /// content warnings. Mastodon 2.8.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The preferences.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is missing, expired or revoked.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<UserPreferences> GetPreferencesAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            "/api/v1/preferences", query: null, MastodonJsonContext.Default.UserPreferences, cancellationToken);

    /// <summary>
    /// Gets a page of an account's posts (<c>GET /api/v1/accounts/:id/statuses</c>), newest first:
    /// the public ones without a token, and those the user may see with one.
    /// </summary>
    /// <param name="accountId">The account's ID.</param>
    /// <param name="parameters">Which posts, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="ArgumentException"><paramref name="accountId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account, or it is suspended.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetStatusesAsync(
        string accountId, AccountStatusesParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(accountId);

        var query = new QueryBuilder();
        parameters?.AddTo(query);

        return client.Http.GetPageAsync(
            $"/api/v1/accounts/{Uri.EscapeDataString(accountId)}/statuses", query, paging,
            MastodonJsonContext.Default.IReadOnlyListStatus, cancellationToken);
    }

    /// <summary>Gets one account (<c>GET /api/v1/accounts/:id</c>), with or without a token.</summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The account; a suspended one comes with <see cref="Account.Suspended"/> set (Mastodon 3.3 and
    /// later).
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Account> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(AccountPath(id), query: null, MastodonJsonContext.Default.Account, cancellationToken);

    /// <summary>
    /// Gets several accounts at once (<c>GET /api/v1/accounts</c>). Mastodon 4.3
    /// (<see cref="ServerFeature.MultipleAccountsAndStatuses"/>).
    /// </summary>
    /// <param name="ids">The accounts' IDs. When it is empty, nothing is sent and the list is empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The accounts; one that does not exist, or is not confirmed yet, is left out.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<Account>> GetManyAsync(
        IReadOnlyList<string> ids, CancellationToken cancellationToken = default) =>
        GetByIdsAsync(
            AccountsPath, ids, withSuspended: false, MastodonJsonContext.Default.IReadOnlyListAccount,
            cancellationToken);

    /// <summary>
    /// Finds an account by its handle, without searching (<c>GET /api/v1/accounts/lookup</c>).
    /// Mastodon 3.4 (<see cref="ServerFeature.AccountLookup"/>).
    /// </summary>
    /// <param name="acct">
    /// The handle: a user name alone (<c>alice</c>) for a local account, or with its server
    /// (<c>bob@example.org</c>) for a remote one the server knows already.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The account.</returns>
    /// <exception cref="ArgumentException"><paramref name="acct"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The server knows no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Account> LookupAsync(string acct, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(acct);

        var query = new QueryBuilder().Add(nameof(acct), acct);

        return client.Http.GetAsync(
            AccountsPath + "/lookup", query, MastodonJsonContext.Default.Account, cancellationToken);
    }

    /// <summary>
    /// Searches for accounts by their name, user name or handle (<c>GET /api/v1/accounts/search</c>).
    /// </summary>
    /// <param name="query">What to search for (<c>q</c>).</param>
    /// <param name="parameters">
    /// How to search, or <see langword="null"/> (the default) for the server's defaults.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The accounts found, best matches first; the next results are read with
    /// <see cref="AccountSearchParameters.Offset"/>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is empty.</exception>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<Account>> SearchAsync(
        string query, AccountSearchParameters? parameters = null, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(query);

        var builder = new QueryBuilder().Add("Q", query);
        parameters?.AddTo(builder);

        return client.Http.GetAsync(
            AccountsPath + "/search", builder, MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);
    }

    /// <summary>
    /// Gets a page of an account's followers (<c>GET /api/v1/accounts/:id/followers</c>), newest
    /// first. The pages go by IDs of the server's own, not the accounts' IDs: take the next page
    /// from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts; empty when the account hides its network.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetFollowersAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) =>
        client.Http.GetPageAsync(
            AccountPath(id) + "/followers", query: null, paging, MastodonJsonContext.Default.IReadOnlyListAccount,
            cancellationToken);

    /// <summary>
    /// Gets a page of the accounts an account follows (<c>GET /api/v1/accounts/:id/following</c>),
    /// newest first. The pages go by IDs of the server's own, not the accounts' IDs: take the next
    /// page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts; empty when the account hides its network.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetFollowingAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) =>
        client.Http.GetPageAsync(
            AccountPath(id) + "/following", query: null, paging, MastodonJsonContext.Default.IReadOnlyListAccount,
            cancellationToken);

    /// <summary>
    /// Gets the user's relationships with several accounts
    /// (<c>GET /api/v1/accounts/relationships</c>).
    /// </summary>
    /// <param name="ids">The accounts' IDs. When it is empty, nothing is sent and the list is empty.</param>
    /// <param name="withSuspended">
    /// Whether to include suspended accounts (<c>with_suspended</c>, sent only when
    /// <see langword="true"/>). Mastodon 4.3.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A relationship for each account the server found.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<Relationship>> GetRelationshipsAsync(
        IReadOnlyList<string> ids, bool withSuspended = false, CancellationToken cancellationToken = default) =>
        GetByIdsAsync(
            AccountsPath + "/relationships", ids, withSuspended, MastodonJsonContext.Default.IReadOnlyListRelationship,
            cancellationToken);

    /// <summary>
    /// Gets, for each of several accounts, the accounts the user follows that follow it
    /// (<c>GET /api/v1/accounts/familiar_followers</c>). Mastodon 3.5
    /// (<see cref="ServerFeature.FamiliarFollowers"/>).
    /// </summary>
    /// <param name="ids">The accounts' IDs. When it is empty, nothing is sent and the list is empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The familiar followers of each account.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<FamiliarFollowers>> GetFamiliarFollowersAsync(
        IReadOnlyList<string> ids, CancellationToken cancellationToken = default) =>
        GetByIdsAsync(
            AccountsPath + "/familiar_followers", ids, withSuspended: false,
            MastodonJsonContext.Default.IReadOnlyListFamiliarFollowers, cancellationToken);

    /// <summary>
    /// Follows an account, or sends it a follow request when it approves its followers
    /// (<c>POST /api/v1/accounts/:id/follow</c>). Called again, it changes the settings of a follow.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="parameters">
    /// How to follow it, or <see langword="null"/> (the default) to send no body, so the server's
    /// defaults apply.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The relationship: <see cref="Relationship.Following"/> or, for a request,
    /// <see cref="Relationship.Requested"/>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The account blocks the user, or the user blocks it.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> FollowAsync(
        string id, FollowParameters? parameters = null, CancellationToken cancellationToken = default) {
        var path = AccountPath(id) + "/follow";

        return parameters is null
            ? PostRelationshipAsync(path, cancellationToken)
            : client.Http.SendJsonAsync(
                HttpMethod.Post, path, parameters.ToBody(), InternalJsonContext.Default.FollowBody,
                MastodonJsonContext.Default.Relationship, cancellationToken);
    }

    /// <summary>
    /// Unfollows an account, or withdraws a follow request (<c>POST /api/v1/accounts/:id/unfollow</c>).
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> UnfollowAsync(string id, CancellationToken cancellationToken = default) =>
        PostRelationshipAsync(AccountPath(id) + "/unfollow", cancellationToken);

    /// <summary>
    /// Removes an account from the user's followers
    /// (<c>POST /api/v1/accounts/:id/remove_from_followers</c>). Mastodon 3.5
    /// (<see cref="ServerFeature.RemoveFromFollowers"/>).
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship, with <see cref="Relationship.FollowedBy"/> cleared.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> RemoveFromFollowersAsync(string id, CancellationToken cancellationToken = default) =>
        PostRelationshipAsync(AccountPath(id) + "/remove_from_followers", cancellationToken);

    /// <summary>
    /// Blocks an account (<c>POST /api/v1/accounts/:id/block</c>), which also ends any follow
    /// between it and the user. The block may take effect after the response, so a client also
    /// removes the account's posts from the timelines it holds.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> BlockAsync(string id, CancellationToken cancellationToken = default) =>
        PostRelationshipAsync(AccountPath(id) + "/block", cancellationToken);

    /// <summary>Unblocks an account (<c>POST /api/v1/accounts/:id/unblock</c>).</summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> UnblockAsync(string id, CancellationToken cancellationToken = default) =>
        PostRelationshipAsync(AccountPath(id) + "/unblock", cancellationToken);

    /// <summary>
    /// Mutes an account (<c>POST /api/v1/accounts/:id/mute</c>): its posts leave the user's
    /// timelines. Called again, it changes the mute's settings.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="notifications">
    /// Whether to mute its notifications too (<c>notifications</c>); <see langword="true"/> by
    /// default.
    /// </param>
    /// <param name="duration">
    /// How long the mute lasts (<c>duration</c>, sent in whole seconds, a fraction of a second
    /// dropped), or <see langword="null"/> (the default) for a mute that does not end. Mastodon 3.3
    /// (<see cref="ServerFeature.MuteDuration"/>).
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> is shorter than one second.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> MuteAsync(
        string id, bool notifications = true, TimeSpan? duration = null, CancellationToken cancellationToken = default) {
        var path = AccountPath(id) + "/mute";

        // Mastodon reads a duration of 0 as a mute that does not end, so a shorter one is refused.
        if (duration is { } length && length < TimeSpan.FromSeconds(1)) {
            throw new ArgumentOutOfRangeException(
                nameof(duration), length,
                "A mute lasts at least one second; leave the duration null for a mute that does not end.");
        }

        var body = new MuteBody { Notifications = notifications, Duration = (long?)duration?.TotalSeconds };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, path, body, InternalJsonContext.Default.MuteBody, MastodonJsonContext.Default.Relationship,
            cancellationToken);
    }

    /// <summary>Unmutes an account (<c>POST /api/v1/accounts/:id/unmute</c>).</summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> UnmuteAsync(string id, CancellationToken cancellationToken = default) =>
        PostRelationshipAsync(AccountPath(id) + "/unmute", cancellationToken);

    /// <summary>
    /// Sets the user's private note on an account (<c>POST /api/v1/accounts/:id/note</c>), which
    /// only the user sees. Mastodon 3.2 (<see cref="ServerFeature.AccountNotes"/>).
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="comment">The note (<c>comment</c>); an empty string clears it.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship, with the note in <see cref="Relationship.Note"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="comment"/> is <see langword="null"/>.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> SetNoteAsync(string id, string comment, CancellationToken cancellationToken = default) {
        var path = AccountPath(id) + "/note";
        ArgumentNullException.ThrowIfNull(comment);

        return client.Http.SendJsonAsync(
            HttpMethod.Post, path, new AccountNoteBody { Comment = comment }, InternalJsonContext.Default.AccountNoteBody,
            MastodonJsonContext.Default.Relationship, cancellationToken);
    }

    /// <summary>
    /// Features (endorses) an account on the user's profile; the user must follow it.
    /// </summary>
    /// <remarks>
    /// Mastodon 4.4 renamed the endpoint (<see cref="ServerFeature.Endorsements"/>). The method
    /// asks the client's server (<see cref="MastodonClient.GetServerAsync"/>): where the feature
    /// is supported (Mastodon 4.4 and later, and the other servers that have it) it sends
    /// <c>POST /api/v1/accounts/:id/endorse</c>, where it is unsupported the older <c>…/pin</c>; on a
    /// server the library cannot answer for (one it does not know, or one that could not be
    /// detected), it sends <c>…/endorse</c> and, if that is not found, <c>…/pin</c>.
    /// </remarks>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship, with <see cref="Relationship.Endorsed"/> set.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonValidationException">The user does not follow the account.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> EndorseAsync(string id, CancellationToken cancellationToken = default) =>
        PostEndorsementAsync(AccountPath(id), "endorse", "pin", cancellationToken);

    /// <summary>
    /// Stops featuring (endorsing) an account on the user's profile.
    /// </summary>
    /// <remarks>
    /// Mastodon 4.4 renamed the endpoint (<see cref="ServerFeature.Endorsements"/>). The method
    /// asks the client's server (<see cref="MastodonClient.GetServerAsync"/>): where the feature
    /// is supported (Mastodon 4.4 and later, and the other servers that have it) it sends
    /// <c>POST /api/v1/accounts/:id/unendorse</c>, where it is unsupported the older <c>…/unpin</c>; on a
    /// server the library cannot answer for (one it does not know, or one that could not be
    /// detected), it sends <c>…/unendorse</c> and, if that is not found, <c>…/unpin</c>.
    /// </remarks>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The relationship, with <see cref="Relationship.Endorsed"/> cleared.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Relationship> UnendorseAsync(string id, CancellationToken cancellationToken = default) =>
        PostEndorsementAsync(AccountPath(id), "unendorse", "unpin", cancellationToken);

    /// <summary>
    /// Gets a page of the accounts an account features on its profile
    /// (<c>GET /api/v1/accounts/:id/endorsements</c>). Mastodon 4.4
    /// (<see cref="ServerFeature.Endorsements"/>). The pages go by IDs of the server's own: take
    /// the next page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the first. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// There is no such account, or the server is older than Mastodon 4.4.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetEndorsementsAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) =>
        client.Http.GetPageAsync(
            AccountPath(id) + "/endorsements", query: null, paging, MastodonJsonContext.Default.IReadOnlyListAccount,
            cancellationToken);

    /// <summary>
    /// Gets a page of the accounts the user features on their profile
    /// (<c>GET /api/v1/endorsements</c>). The pages go by IDs of the server's own: take the next
    /// page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the first. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<Page<Account>> GetMyEndorsementsAsync(
        Paging? paging = null, CancellationToken cancellationToken = default) =>
        client.Http.GetPageAsync(
            "/api/v1/endorsements", query: null, paging, MastodonJsonContext.Default.IReadOnlyListAccount,
            cancellationToken);

    /// <summary>
    /// Gets the hashtags an account features on its profile
    /// (<c>GET /api/v1/accounts/:id/featured_tags</c>). Mastodon 3.3.
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The featured hashtags.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<FeaturedTag>> GetFeaturedTagsAsync(
        string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            AccountPath(id) + "/featured_tags", query: null, MastodonJsonContext.Default.IReadOnlyListFeaturedTag,
            cancellationToken);

    /// <summary>
    /// Gets the user's lists that hold an account (<c>GET /api/v1/accounts/:id/lists</c>).
    /// </summary>
    /// <param name="id">The account's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The lists; empty when the account is in none of them.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such account.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<MastodonList>> GetListsContainingAsync(
        string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            AccountPath(id) + "/lists", query: null, MastodonJsonContext.Default.IReadOnlyListMastodonList,
            cancellationToken);

    /// <summary>
    /// Registers a new account (<c>POST /api/v1/accounts</c>), on a client holding the app's own
    /// token (<see cref="MastodonAuthorization.GetAppTokenAsync"/>) with the <c>write:accounts</c>
    /// scope.
    /// </summary>
    /// <remarks>
    /// Mastodon 5.0 deprecates this endpoint in favor of signing up through OAuth
    /// (<see cref="OAuthPrompt.Create"/>), and a server may turn it off: prefer that where the
    /// server supports <see cref="ServerFeature.OAuthSignUp"/>. GoToSocial, Akkoma, Pleroma and
    /// Mastodon before 5.0 still sign up this way. The new user usually confirms their e-mail
    /// address, and on some servers waits for approval, before the token works;
    /// <see cref="VerifyCredentialsAsync"/> with <c>allowNonfunctional</c> says where it stands, and
    /// <see cref="ResendConfirmationEmailAsync"/> sends the confirmation again.
    /// </remarks>
    /// <param name="parameters">The new account.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new user's access token.</returns>
    /// <exception cref="ArgumentException">
    /// The user name, e-mail address, password or locale is empty.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the account, such as a user name already taken, with each field's details.
    /// </exception>
    /// <exception cref="MastodonForbiddenException">The server does not take sign-ups this way.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<OAuthToken> RegisterAsync(
        RegistrationParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        if (string.IsNullOrEmpty(parameters.Username) || string.IsNullOrEmpty(parameters.Email)
            || string.IsNullOrEmpty(parameters.Password) || string.IsNullOrEmpty(parameters.Locale)) {
            throw new ArgumentException(
                "A new account needs a user name, an e-mail address, a password and a locale.", nameof(parameters));
        }

        return client.Http.SendJsonAsync(
            HttpMethod.Post, AccountsPath, parameters.ToBody(), InternalJsonContext.Default.RegistrationBody,
            MastodonJsonContext.Default.OAuthToken, cancellationToken, bodyHoldsSecrets: true);
    }

    /// <summary>
    /// Sends the confirmation e-mail again to a user who registered but has not confirmed their
    /// address (<c>POST /api/v1/emails/confirmations</c>), on a client holding that user's token,
    /// from the app the user registered with. Mastodon 3.4.
    /// </summary>
    /// <param name="email">
    /// A new address to send it to, which replaces the one given at registration (<c>email</c>),
    /// or <see langword="null"/> (the default) to keep it.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has accepted the request.</returns>
    /// <exception cref="MastodonForbiddenException">
    /// The address is confirmed already, or the token is not from the app the user registered with.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task ResendConfirmationEmailAsync(string? email = null, CancellationToken cancellationToken = default) {
        var content = string.IsNullOrEmpty(email)
            ? null
            : MastodonHttp.CreateJsonContent(
                new EmailConfirmationBody { Email = email }, InternalJsonContext.Default.EmailConfirmationBody);

        return client.Http.SendAsync(
            HttpMethod.Post, "/api/v1/emails/confirmations", query: null, content, cancellationToken);
    }

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string AccountPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{AccountsPath}/{Uri.EscapeDataString(id)}";
    }

    private Task<Relationship> PostRelationshipAsync(string path, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, path, query: null, content: null, MastodonJsonContext.Default.Relationship,
            cancellationToken);

    // The methods that take several accounts' IDs: id[]=…, and with_suspended where it is asked for.
    private async Task<IReadOnlyList<T>> GetByIdsAsync<T>(
        string path, IReadOnlyList<string> ids, bool withSuspended, JsonTypeInfo<IReadOnlyList<T>> responseType,
        CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0) {
            return [];
        }

        var query = new QueryBuilder().AddArray("Id", ids).Add(nameof(withSuspended), withSuspended ? true : null);

        return await client.Http.GetAsync(path, query, responseType, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Relationship> PostEndorsementAsync(
        string accountPath, string action, string olderAction, CancellationToken cancellationToken) {
        var support = await GetEndorsementSupportAsync(cancellationToken).ConfigureAwait(false);

        if (support == FeatureSupport.Unsupported) {
            return await PostRelationshipAsync($"{accountPath}/{olderAction}", cancellationToken).ConfigureAwait(false);
        }

        try {
            return await PostRelationshipAsync($"{accountPath}/{action}", cancellationToken).ConfigureAwait(false);
        } catch (MastodonNotFoundException) when (support == FeatureSupport.Unknown) {
            // A server without the newer endpoint answers it 404; the older one may still be there.
            return await PostRelationshipAsync($"{accountPath}/{olderAction}", cancellationToken).ConfigureAwait(false);
        }
    }

    // A server that could not be detected is treated as one whose version settles nothing.
    private async Task<FeatureSupport> GetEndorsementSupportAsync(CancellationToken cancellationToken) =>
        await client.TryGetServerAsync("trying the newer endorsement path, then the older", cancellationToken)
            .ConfigureAwait(false) is { } server
            ? ServerFeatures.Get(server, ServerFeature.Endorsements)
            : FeatureSupport.Unknown;
}
