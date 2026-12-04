using System.Collections;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// An immutable set of OAuth scopes: what an app may ask for when it registers, and what an
/// authorization or an app token asks for. The scopes are constants here, high-level
/// (<see cref="Read"/>, <see cref="Write"/>) and granular (<see cref="ReadStatuses"/>); any other
/// string is kept as given, for a scope the library does not name. <see cref="ToString"/> writes
/// them space-separated, as the wire carries them.
/// </summary>
/// <remarks>
/// Granular scopes ask for no more than an app needs, which the authorization page shows the
/// user. <see cref="AuthorizationServerMetadata.ScopesSupported"/> lists what a server knows
/// (Mastodon 4.3 and later).
/// </remarks>
public sealed class OAuthScopes: IReadOnlyCollection<string>, IEquatable<OAuthScopes> {
    /// <summary>Reading everything the user can read (<c>read</c>).</summary>
    public const string Read = "read";

    /// <summary>Changing everything the user can change (<c>write</c>).</summary>
    public const string Write = "write";

    /// <summary>
    /// Managing follows, blocks and mutes (<c>follow</c>). Deprecated since Mastodon 3.5 in favor
    /// of <see cref="ReadFollows"/>, <see cref="WriteFollows"/> and the block and mute scopes.
    /// </summary>
    public const string Follow = "follow";

    /// <summary>Receiving Web Push notifications (<c>push</c>).</summary>
    public const string Push = "push";

    /// <summary>
    /// Reading the user's own profile and nothing else (<c>profile</c>): enough to verify who
    /// signed in. Mastodon 4.3.
    /// </summary>
    public const string Profile = "profile";

    /// <summary>Reading accounts (<c>read:accounts</c>).</summary>
    public const string ReadAccounts = "read:accounts";

    /// <summary>Reading the user's blocks (<c>read:blocks</c>).</summary>
    public const string ReadBlocks = "read:blocks";

    /// <summary>Reading the user's bookmarks, which Mastodon 5.0 calls saved posts (<c>read:bookmarks</c>).</summary>
    public const string ReadBookmarks = "read:bookmarks";

    /// <summary>Reading collections (<c>read:collections</c>). Mastodon 4.6.</summary>
    public const string ReadCollections = "read:collections";

    /// <summary>
    /// Reading the user's favorites, which Mastodon 5.0 calls likes (<c>read:</c> and the word
    /// spelled the British way, as the server knows it).
    /// </summary>
    public const string ReadFavorites = "read:favourites"; // american-english: allow

    /// <summary>Reading the user's filters (<c>read:filters</c>).</summary>
    public const string ReadFilters = "read:filters";

    /// <summary>Reading who the user follows and who follows them (<c>read:follows</c>).</summary>
    public const string ReadFollows = "read:follows";

    /// <summary>Reading the user's lists (<c>read:lists</c>).</summary>
    public const string ReadLists = "read:lists";

    /// <summary>Reading the user's mutes (<c>read:mutes</c>).</summary>
    public const string ReadMutes = "read:mutes";

    /// <summary>Reading the user's notifications (<c>read:notifications</c>).</summary>
    public const string ReadNotifications = "read:notifications";

    /// <summary>Searching (<c>read:search</c>).</summary>
    public const string ReadSearch = "read:search";

    /// <summary>Reading statuses and timelines (<c>read:statuses</c>).</summary>
    public const string ReadStatuses = "read:statuses";

    /// <summary>Changing the user's profile (<c>write:accounts</c>).</summary>
    public const string WriteAccounts = "write:accounts";

    /// <summary>Blocking and unblocking (<c>write:blocks</c>).</summary>
    public const string WriteBlocks = "write:blocks";

    /// <summary>Adding and removing bookmarks (<c>write:bookmarks</c>).</summary>
    public const string WriteBookmarks = "write:bookmarks";

    /// <summary>Changing collections (<c>write:collections</c>). Mastodon 4.6.</summary>
    public const string WriteCollections = "write:collections";

    /// <summary>Changing direct conversations (<c>write:conversations</c>).</summary>
    public const string WriteConversations = "write:conversations";

    /// <summary>
    /// Favoriting and undoing favorites, which Mastodon 5.0 calls likes (<c>write:</c> and the
    /// word spelled the British way, as the server knows it).
    /// </summary>
    public const string WriteFavorites = "write:favourites"; // american-english: allow

    /// <summary>Changing the user's filters (<c>write:filters</c>).</summary>
    public const string WriteFilters = "write:filters";

    /// <summary>Following and unfollowing (<c>write:follows</c>).</summary>
    public const string WriteFollows = "write:follows";

    /// <summary>Changing the user's lists (<c>write:lists</c>).</summary>
    public const string WriteLists = "write:lists";

    /// <summary>Uploading media (<c>write:media</c>).</summary>
    public const string WriteMedia = "write:media";

    /// <summary>Muting and unmuting (<c>write:mutes</c>).</summary>
    public const string WriteMutes = "write:mutes";

    /// <summary>Dismissing notifications (<c>write:notifications</c>).</summary>
    public const string WriteNotifications = "write:notifications";

    /// <summary>Reporting accounts and statuses (<c>write:reports</c>).</summary>
    public const string WriteReports = "write:reports";

    /// <summary>Posting, editing and deleting statuses (<c>write:statuses</c>).</summary>
    public const string WriteStatuses = "write:statuses";

    /// <summary>Reading everything the moderation API offers (<c>admin:read</c>).</summary>
    public const string AdminRead = "admin:read";

    /// <summary>Reading accounts through the moderation API (<c>admin:read:accounts</c>).</summary>
    public const string AdminReadAccounts = "admin:read:accounts";

    /// <summary>Reading canonical e-mail blocks (<c>admin:read:canonical_email_blocks</c>).</summary>
    public const string AdminReadCanonicalEmailBlocks = "admin:read:canonical_email_blocks";

    /// <summary>Reading allowed domains (<c>admin:read:domain_allows</c>).</summary>
    public const string AdminReadDomainAllows = "admin:read:domain_allows";

    /// <summary>Reading blocked domains (<c>admin:read:domain_blocks</c>).</summary>
    public const string AdminReadDomainBlocks = "admin:read:domain_blocks";

    /// <summary>Reading blocked e-mail domains (<c>admin:read:email_domain_blocks</c>).</summary>
    public const string AdminReadEmailDomainBlocks = "admin:read:email_domain_blocks";

    /// <summary>Reading IP blocks (<c>admin:read:ip_blocks</c>).</summary>
    public const string AdminReadIpBlocks = "admin:read:ip_blocks";

    /// <summary>Reading reports (<c>admin:read:reports</c>).</summary>
    public const string AdminReadReports = "admin:read:reports";

    /// <summary>Everything the moderation API can change (<c>admin:write</c>).</summary>
    public const string AdminWrite = "admin:write";

    /// <summary>Moderating accounts (<c>admin:write:accounts</c>).</summary>
    public const string AdminWriteAccounts = "admin:write:accounts";

    /// <summary>Changing canonical e-mail blocks (<c>admin:write:canonical_email_blocks</c>).</summary>
    public const string AdminWriteCanonicalEmailBlocks = "admin:write:canonical_email_blocks";

    /// <summary>Changing allowed domains (<c>admin:write:domain_allows</c>).</summary>
    public const string AdminWriteDomainAllows = "admin:write:domain_allows";

    /// <summary>Changing blocked domains (<c>admin:write:domain_blocks</c>).</summary>
    public const string AdminWriteDomainBlocks = "admin:write:domain_blocks";

    /// <summary>Changing blocked e-mail domains (<c>admin:write:email_domain_blocks</c>).</summary>
    public const string AdminWriteEmailDomainBlocks = "admin:write:email_domain_blocks";

    /// <summary>Changing IP blocks (<c>admin:write:ip_blocks</c>).</summary>
    public const string AdminWriteIpBlocks = "admin:write:ip_blocks";

    /// <summary>Acting on reports (<c>admin:write:reports</c>).</summary>
    public const string AdminWriteReports = "admin:write:reports";

    private readonly string[] scopes;

    /// <summary>Initializes a set of the given scopes, each kept once, in the order given.</summary>
    /// <param name="scopes">The scopes, such as <see cref="Read"/> and <see cref="Push"/>.</param>
    /// <exception cref="ArgumentException">A scope is empty or contains whitespace.</exception>
    public OAuthScopes(params IEnumerable<string> scopes) {
        ArgumentNullException.ThrowIfNull(scopes);

        var distinct = new List<string>();

        foreach (var scope in scopes) {
            if (string.IsNullOrEmpty(scope) || scope.Any(char.IsWhiteSpace)) {
                throw new ArgumentException("A scope must be a non-empty string without whitespace.", nameof(scopes));
            }

            if (!distinct.Contains(scope, StringComparer.Ordinal)) {
                distinct.Add(scope);
            }
        }

        this.scopes = [.. distinct];
    }

    /// <summary>Gets how many scopes the set holds.</summary>
    public int Count => scopes.Length;

    /// <summary>Gets whether the set holds no scope.</summary>
    public bool IsEmpty => scopes.Length == 0;

    /// <summary>Reads scopes written as the wire writes them: separated by spaces.</summary>
    /// <param name="scopes">The scopes, such as <c>read write push</c>, or <see langword="null"/>.</param>
    /// <returns>The set; empty for <see langword="null"/> or an empty string.</returns>
    public static OAuthScopes Parse(string? scopes) =>
        new((scopes ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Gets whether the set holds a scope, compared exactly.</summary>
    /// <param name="scope">The scope.</param>
    /// <returns><see langword="true"/> when the set holds it.</returns>
    public bool Contains(string scope) => scopes.Contains(scope, StringComparer.Ordinal);

    /// <summary>Returns an enumerator over the scopes, in the order given.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)scopes).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Gets whether two sets hold the same scopes, in any order.</summary>
    /// <param name="other">The other set.</param>
    /// <returns><see langword="true"/> when they hold the same scopes.</returns>
    public bool Equals(OAuthScopes? other) =>
        other is not null && other.Count == Count && scopes.All(other.Contains);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as OAuthScopes);

    /// <inheritdoc/>
    public override int GetHashCode() {
        var hash = 0;

        foreach (var scope in scopes) {
            hash ^= StringComparer.Ordinal.GetHashCode(scope);
        }

        return hash;
    }

    /// <summary>Returns the scopes separated by spaces, as the wire writes them.</summary>
    /// <returns>The scopes, such as <c>read write push</c>; empty for an empty set.</returns>
    public override string ToString() => string.Join(' ', scopes);
}
