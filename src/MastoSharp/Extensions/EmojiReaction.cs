namespace Oire.MastoSharp.Extensions;

/// <summary>
/// One emoji the accounts reacted to a status with, and how many did: an extension of Akkoma,
/// Pleroma, Fedibird, Mitra, Iceshrimp.NET, Sharkey and other servers, not Mastodon's
/// (<see cref="Servers.ServerFeature.EmojiReactions"/>). <see cref="Models.Status.EmojiReactions"/>
/// reads them from whichever field the server sends them in.
/// </summary>
public sealed record EmojiReaction {
    /// <summary>
    /// Gets the emoji: a Unicode emoji, or a custom emoji's shortcode without colons, followed by
    /// <c>@</c> and its server for a remote custom emoji (<c>blobcat@example.org</c>). In
    /// <see cref="Models.Status.EmojiReactions"/> it is written so on every server, whatever form
    /// the server sent, and <see cref="ReactionsApi.ReactAsync"/> takes it back as it is.
    /// </summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how many accounts reacted with the emoji.</summary>
    public int Count { get; init; }

    /// <summary>
    /// Gets whether the user reacted with the emoji; <see langword="false"/> as well when there is
    /// no signed-in user.
    /// </summary>
    public bool Me { get; init; }

    /// <summary>
    /// Gets the address of a custom emoji's image, or <see langword="null"/> for a Unicode emoji,
    /// or when the server does not send it.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// Gets the address of a still version of a custom emoji's image, or <see langword="null"/>
    /// for a Unicode emoji, or when the server does not send it (Akkoma and Pleroma send only
    /// <see cref="Url"/>).
    /// </summary>
    public string? StaticUrl { get; init; }

    /// <summary>
    /// Gets the server a remote custom emoji comes from, as Fedibird sends it apart from the
    /// name, or <see langword="null"/> for a local or a Unicode emoji, and on the servers that
    /// put the server in the name.
    /// </summary>
    public string? Domain { get; init; }

    /// <summary>
    /// Gets the IDs of the accounts that reacted with the emoji, oldest first, where the server
    /// sends them (Akkoma 3.2 and later, Fedibird, Iceshrimp.NET). Empty when it does not;
    /// <see cref="ReactionsApi.GetAsync"/> gets the accounts themselves on every server that can
    /// list them.
    /// </summary>
    public IReadOnlyList<string> AccountIds { get; init => field = value ?? []; } = [];
}
