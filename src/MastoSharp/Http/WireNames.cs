namespace Oire.MastoSharp.Http;

/// <summary>
/// The wire strings the naming policy cannot produce from the library's C# names. The library's
/// names are American English (<c>Favorited</c>); Mastodon's paths, JSON names and notification
/// type spell the word the British way, and a server understands only its own spelling, so those
/// strings live here and nowhere else. Each task adds the ones its endpoints and entities use.
/// </summary>
internal static class WireNames {
    /// <summary>The <c>favourited</c> JSON name: whether the user favorited a status.</summary>
    public const string Favorited = "favourited";

    /// <summary>The <c>favourited_by</c> path segment: the accounts that favorited a status.</summary>
    public const string FavoritedBy = "favourited_by";

    /// <summary>The <c>favourites_count</c> JSON name: how many times a status was favorited.</summary>
    public const string FavoritesCount = "favourites_count";

    /// <summary>The path segment of the user's favorites list, under <c>/api/v1/</c>, spelled the British way.</summary>
    public const string Favorites = "favourites"; // american-english: allow

    /// <summary>The notification type of a favorite, spelled the British way.</summary>
    public const string FavoriteNotificationType = "favourite"; // american-english: allow

    /// <summary>The path segment that favorites a status, spelled the British way.</summary>
    public const string Favorite = "favourite"; // american-english: allow

    /// <summary>The <c>unfavourite</c> path segment: undoes a favorite.</summary>
    public const string Unfavorite = "unfavourite";

    /// <summary>
    /// The <c>can_favourite</c> JSON name of GoToSocial's interaction policies: who may favorite a
    /// post.
    /// </summary>
    public const string CanFavorite = "can_favourite";

    /// <summary>
    /// The type of a favorite waiting for approval in GoToSocial's interaction requests, spelled
    /// the British way.
    /// </summary>
    public const string FavoriteInteraction = "favourite"; // american-english: allow
}
