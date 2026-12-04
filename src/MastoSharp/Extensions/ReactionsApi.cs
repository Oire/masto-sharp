using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// Emoji reactions on posts, an extension of other servers, not Mastodon's
/// (<see cref="ServerFeature.EmojiReactions"/>): reacting to a status with an emoji, taking the
/// reaction back, and who reacted with what. Reached through <see cref="MastodonClient.Reactions"/>.
/// </summary>
/// <remarks>
/// <para>
/// Each server has its own paths, and the client sends the ones of the server it talks to
/// (<see cref="MastodonClient.GetServerAsync"/>: <see cref="MastodonClientOptions.Server"/>, or the
/// server detected once on the first call that needs it): Pleroma's on Akkoma, Pleroma and Mitra
/// (<c>/api/v1/pleroma/statuses/:id/reactions</c>), Fedibird's
/// (<c>/api/v1/statuses/:id/emoji_reactions</c>), and those of Iceshrimp.NET's, Sharkey's and
/// Firefish's Mastodon layers (<c>/api/v1/statuses/:id/react</c> and <c>…/unreact</c>). On any
/// other server, Mastodon and glitch-soc included, every call throws a
/// <see cref="NotSupportedException"/> naming the software, before any request.
/// </para>
/// <para>
/// An emoji is a Unicode emoji (<c>👍</c>, <c>👋🏽</c>) or a custom emoji's shortcode, with or
/// without colons (<c>blobcat</c> or <c>:blobcat:</c>), followed by <c>@</c> and its server for a
/// remote one (<c>blobcat@example.org</c>), as <see cref="EmojiReaction.Name"/> gives it. The
/// client writes it in the form each server takes and escapes it in the path.
/// </para>
/// <para>
/// Fedibird, Sharkey and Firefish keep one reaction per account and post: reacting again with
/// another emoji leaves the first, and taking a reaction back on Fedibird takes back the user's
/// reaction whatever the emoji.
/// </para>
/// </remarks>
public sealed class ReactionsApi {
    private const string StatusesPath = "/api/v1/statuses";
    private const string PleromaStatusesPath = "/api/v1/pleroma/statuses";

    // The largest page each server gives (Fedibird's limit_param, Iceshrimp.NET's LinkPagination).
    private const int FedibirdPageLimit = 80;
    private const int IceshrimpNetPageLimit = 60;

    private readonly MastodonClient client;

    internal ReactionsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Reacts to a status with an emoji: <c>PUT /api/v1/pleroma/statuses/:id/reactions/:emoji</c>
    /// on Akkoma, Pleroma and Mitra; <c>PUT /api/v1/statuses/:id/emoji_reactions/:emoji</c> on
    /// Fedibird; <c>POST /api/v1/statuses/:id/react/:emoji</c> on Iceshrimp.NET, Sharkey and
    /// Firefish. <see cref="ServerFeature.EmojiReactions"/>.
    /// </summary>
    /// <param name="statusId">The status's ID.</param>
    /// <param name="emoji">
    /// The emoji: a Unicode emoji, or a custom emoji's shortcode with or without colons,
    /// <c>shortcode@server</c> for a remote one.
    /// </param>
    /// <param name="cancellationToken">Cancels the request, and the detection of the server if it waits for one.</param>
    /// <returns>The status, with its reactions as they are now.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="statusId"/> or <paramref name="emoji"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="statusId"/> is empty, or <paramref name="emoji"/> is empty, white space or
    /// colons alone.
    /// </exception>
    /// <exception cref="NotSupportedException">The server has no reaction API the library knows.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// There is no status with that ID the user may see, or the server knows no such emoji.
    /// </exception>
    /// <exception cref="MastodonException">The request, or the detection of the server, failed otherwise.</exception>
    public async Task<Status> ReactAsync(string statusId, string emoji, CancellationToken cancellationToken = default) {
        var id = EscapeId(statusId);
        CheckEmoji(emoji, nameof(emoji));
        var (style, _) = await GetStyleAsync(cancellationToken).ConfigureAwait(false);
        var segment = Uri.EscapeDataString(ReactionEmoji.ForPath(emoji, style));

        var (method, path) = style switch {
            ReactionApiStyle.Pleroma => (HttpMethod.Put, $"{PleromaStatusesPath}/{id}/reactions/{segment}"),
            ReactionApiStyle.Fedibird => (HttpMethod.Put, $"{StatusesPath}/{id}/emoji_reactions/{segment}"),
            _ => (HttpMethod.Post, $"{StatusesPath}/{id}/react/{segment}"),
        };

        return await client.Http
            .SendAsync(method, path, query: null, content: null, MastodonJsonContext.Default.Status, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Takes back the user's reaction to a status: <c>DELETE
    /// /api/v1/pleroma/statuses/:id/reactions/:emoji</c> on Akkoma, Pleroma and Mitra;
    /// <c>POST /api/v1/statuses/:id/emoji_unreaction</c> on Fedibird, which takes back the user's
    /// one reaction whatever the emoji; <c>POST /api/v1/statuses/:id/unreact/:emoji</c> on
    /// Iceshrimp.NET, Sharkey and Firefish. <see cref="ServerFeature.EmojiReactions"/>.
    /// </summary>
    /// <param name="statusId">The status's ID.</param>
    /// <param name="emoji">
    /// The emoji: a Unicode emoji, or a custom emoji's shortcode with or without colons,
    /// <c>shortcode@server</c> for a remote one. Fedibird does not send it, but it is checked all
    /// the same.
    /// </param>
    /// <param name="cancellationToken">Cancels the request, and the detection of the server if it waits for one.</param>
    /// <returns>The status, with its reactions as they are now.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="statusId"/> or <paramref name="emoji"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="statusId"/> is empty, or <paramref name="emoji"/> is empty, white space or
    /// colons alone.
    /// </exception>
    /// <exception cref="NotSupportedException">The server has no reaction API the library knows.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// There is no status with that ID the user may see, or (on Fedibird) the user has not reacted
    /// to it.
    /// </exception>
    /// <exception cref="MastodonException">The request, or the detection of the server, failed otherwise.</exception>
    public async Task<Status> UnreactAsync(string statusId, string emoji, CancellationToken cancellationToken = default) {
        var id = EscapeId(statusId);
        CheckEmoji(emoji, nameof(emoji));
        var (style, _) = await GetStyleAsync(cancellationToken).ConfigureAwait(false);
        var segment = Uri.EscapeDataString(ReactionEmoji.ForPath(emoji, style));

        var (method, path) = style switch {
            ReactionApiStyle.Pleroma => (HttpMethod.Delete, $"{PleromaStatusesPath}/{id}/reactions/{segment}"),
            ReactionApiStyle.Fedibird => (HttpMethod.Post, $"{StatusesPath}/{id}/emoji_unreaction"),
            _ => (HttpMethod.Post, $"{StatusesPath}/{id}/unreact/{segment}"),
        };

        return await client.Http
            .SendAsync(method, path, query: null, content: null, MastodonJsonContext.Default.Status, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the emoji the accounts reacted to a status with, and the accounts that did, in the
    /// order the server gives them. <see cref="ServerFeature.EmojiReactions"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// On Akkoma, Pleroma and Mitra it is one request,
    /// <c>GET /api/v1/pleroma/statuses/:id/reactions</c>. Fedibird and Iceshrimp.NET list the
    /// accounts apart from the emoji, so the client reads the status (<c>GET
    /// /api/v1/statuses/:id</c>) and then every page of who reacted (Fedibird's <c>GET
    /// /api/v1/statuses/:id/emoji_reactioned_by</c>, Iceshrimp.NET's <c>GET
    /// /api/v1/statuses/:id/reactions</c>), and joins them; on a post with many reactions that is
    /// several requests. Sharkey's and Firefish's Mastodon layers cannot list who reacted, and
    /// throw a <see cref="NotSupportedException"/>; <see cref="Status.EmojiReactions"/> still has
    /// the emoji and their counts there.
    /// </para>
    /// <para>
    /// An emoji given is matched whatever its form (with or without colons, with or without the
    /// emoji presentation selector), and only its reaction is returned.
    /// </para>
    /// </remarks>
    /// <param name="statusId">The status's ID.</param>
    /// <param name="emoji">
    /// One emoji to get the accounts of, or <see langword="null"/> (the default) for every emoji.
    /// </param>
    /// <param name="cancellationToken">Cancels the requests, and the detection of the server if it waits for one.</param>
    /// <returns>The reactions with their accounts; empty when there are none (or none with that emoji).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="statusId"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="statusId"/> is empty, or <paramref name="emoji"/> is empty, white space or
    /// colons alone.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// The server has no reaction API the library knows, or one that cannot list who reacted.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">There is no status with that ID the user may see.</exception>
    /// <exception cref="MastodonException">A request, or the detection of the server, failed otherwise.</exception>
    public async Task<IReadOnlyList<EmojiReactionAccounts>> GetAsync(
        string statusId, string? emoji = null, CancellationToken cancellationToken = default) {
        var id = EscapeId(statusId);

        if (emoji is not null) {
            CheckEmoji(emoji, nameof(emoji));
        }

        var (style, server) = await GetStyleAsync(cancellationToken).ConfigureAwait(false);

        return style switch {
            ReactionApiStyle.Pleroma => await GetPleromaAsync(id, emoji, cancellationToken).ConfigureAwait(false),
            ReactionApiStyle.Fedibird => await GetFedibirdAsync(id, emoji, cancellationToken).ConfigureAwait(false),
            ReactionApiStyle.IceshrimpNet => await GetIceshrimpNetAsync(id, emoji, cancellationToken).ConfigureAwait(false),
            _ => throw new NotSupportedException(
                $"The server runs {Describe(server)}, whose Mastodon API cannot list who reacted to a post."),
        };
    }

    private async Task<IReadOnlyList<EmojiReactionAccounts>> GetPleromaAsync(
        string id, string? emoji, CancellationToken cancellationToken) {
        var reactions = await client.Http
            .GetAsync(
                $"{PleromaStatusesPath}/{id}/reactions", query: null,
                MastodonJsonContext.Default.IReadOnlyListEmojiReactionAccounts, cancellationToken)
            .ConfigureAwait(false);

        return [
            .. reactions
                .Select(reaction => reaction with { Name = ReactionEmoji.ToName(reaction.Name, domain: null) })
                .Where(reaction => emoji is null || ReactionEmoji.AreSame(reaction.Name, emoji)),
        ];
    }

    private async Task<IReadOnlyList<EmojiReactionAccounts>> GetFedibirdAsync(
        string id, string? emoji, CancellationToken cancellationToken) {
        var reactions = await GetStatusReactionsAsync(id, emoji, cancellationToken).ConfigureAwait(false);

        if (reactions.Count == 0) {
            return [];
        }

        var wanted = reactions.SelectMany(reaction => reaction.AccountIds).ToHashSet(StringComparer.Ordinal);
        var accounts = new Dictionary<string, Account>(StringComparer.Ordinal);

        await ReadAllPagesAsync(
            $"{StatusesPath}/{id}/emoji_reactioned_by", FedibirdPageLimit,
            MastodonJsonContext.Default.IReadOnlyListAccount,
            page => {
                foreach (var account in page) {
                    accounts.TryAdd(account.Id, account);
                }

                // Every account the reactions name is read: the rest of the pages can wait.
                return wanted.All(accounts.ContainsKey);
            },
            cancellationToken).ConfigureAwait(false);

        return [
            .. reactions.Select(reaction => ToAccounts(
                reaction,
                [.. reaction.AccountIds.Select(accountId => accounts.GetValueOrDefault(accountId)).OfType<Account>()])),
        ];
    }

    private async Task<IReadOnlyList<EmojiReactionAccounts>> GetIceshrimpNetAsync(
        string id, string? emoji, CancellationToken cancellationToken) {
        var reactions = await GetStatusReactionsAsync(id, emoji, cancellationToken).ConfigureAwait(false);

        if (reactions.Count == 0) {
            return [];
        }

        var accountsByEmoji = new Dictionary<string, List<Account>>(StringComparer.Ordinal);

        await ReadAllPagesAsync(
            $"{StatusesPath}/{id}/reactions", IceshrimpNetPageLimit,
            InternalJsonContext.Default.IReadOnlyListReactionAccountEntry,
            page => {
                foreach (var entry in page) {
                    if (entry.Account is null) {
                        continue;
                    }

                    var key = ReactionEmoji.Key(entry.Name);

                    if (!accountsByEmoji.TryGetValue(key, out var accounts)) {
                        accountsByEmoji[key] = accounts = [];
                    }

                    accounts.Add(entry.Account);
                }

                return false;
            },
            cancellationToken).ConfigureAwait(false);

        return [
            .. reactions.Select(reaction => ToAccounts(
                reaction,
                accountsByEmoji.TryGetValue(ReactionEmoji.Key(reaction.Name), out var accounts) ? accounts : [])),
        ];
    }

    private async Task<IReadOnlyList<EmojiReaction>> GetStatusReactionsAsync(
        string id, string? emoji, CancellationToken cancellationToken) {
        var status = await client.Http
            .GetAsync($"{StatusesPath}/{id}", query: null, MastodonJsonContext.Default.Status, cancellationToken)
            .ConfigureAwait(false);

        return [.. status.EmojiReactions.Where(reaction => emoji is null || ReactionEmoji.AreSame(reaction.Name, emoji))];
    }

    // Reads a list a page at a time, following each page's Link header, until there is no next
    // page, a page comes back empty or the same again, or read says it has what it needs.
    private async Task ReadAllPagesAsync<T>(
        string path, int limit, JsonTypeInfo<IReadOnlyList<T>> itemsType, Func<IReadOnlyList<T>, bool> read,
        CancellationToken cancellationToken) {
        Paging? paging = new(Limit: limit);

        while (paging is not null) {
            var query = new QueryBuilder();
            paging.AddTo(query);
            var page = await client.Http.GetPageAsync(path, query, itemsType, cancellationToken).ConfigureAwait(false);

            if (page.Items.Count == 0 || read(page.Items) || page.Next == paging) {
                return;
            }

            paging = page.Next;
        }
    }

    private static EmojiReactionAccounts ToAccounts(EmojiReaction reaction, IReadOnlyList<Account> accounts) => new() {
        Name = reaction.Name,
        Count = reaction.Count,
        Me = reaction.Me,
        Url = reaction.Url,
        StaticUrl = reaction.StaticUrl,
        Accounts = accounts,
    };

    private async Task<(ReactionApiStyle Style, ServerInfo Server)> GetStyleAsync(CancellationToken cancellationToken) {
        var server = await client.GetServerAsync(cancellationToken).ConfigureAwait(false);
        var style = GetStyle(server.Software);

        return style == ReactionApiStyle.None
            ? throw new NotSupportedException(
                $"The server runs {Describe(server)}, which has no emoji reaction API on posts the library knows.")
            : (style, server);
    }

    internal static ReactionApiStyle GetStyle(ServerSoftware software) {
        if (software == ServerSoftware.Akkoma || software == ServerSoftware.Pleroma || software == ServerSoftware.Mitra) {
            return ReactionApiStyle.Pleroma;
        }

        if (software == ServerSoftware.Fedibird) {
            return ReactionApiStyle.Fedibird;
        }

        if (software == ServerSoftware.IceshrimpNet) {
            return ReactionApiStyle.IceshrimpNet;
        }

        return software == ServerSoftware.Sharkey || software == ServerSoftware.Firefish
            ? ReactionApiStyle.Sharkey
            : ReactionApiStyle.None;
    }

    private static string Describe(ServerInfo server) =>
        server.SoftwareName.Length > 0 ? server.SoftwareName
        : server.Software.Value.Length > 0 ? server.Software.Value
        : "software it does not name";

    private static string EscapeId(string statusId) {
        ArgumentException.ThrowIfNullOrEmpty(statusId);

        return Uri.EscapeDataString(statusId);
    }

    private static void CheckEmoji(string emoji, string paramName) {
        ArgumentException.ThrowIfNullOrWhiteSpace(emoji, paramName);

        if (ReactionEmoji.ToBare(emoji).Length == 0 || emoji.Trim().All(character => character == ':')) {
            throw new ArgumentException("The emoji is colons alone.", paramName);
        }
    }
}
