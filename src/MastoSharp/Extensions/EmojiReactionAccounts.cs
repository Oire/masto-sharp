using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// One emoji the accounts reacted to a status with, and the accounts that did, as
/// <see cref="ReactionsApi.GetAsync"/> returns it (<see cref="Servers.ServerFeature.EmojiReactions"/>).
/// </summary>
public sealed record EmojiReactionAccounts {
    /// <summary>
    /// Gets the emoji: a Unicode emoji, or a custom emoji's shortcode without colons, followed by
    /// <c>@</c> and its server for a remote custom emoji, as <see cref="EmojiReaction.Name"/> has it.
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
    /// for a Unicode emoji, or when the server does not send it.
    /// </summary>
    public string? StaticUrl { get; init; }

    /// <summary>
    /// Gets the accounts that reacted with the emoji. It can hold fewer than <see cref="Count"/>
    /// where the server does not show every account (one the user blocks, say).
    /// </summary>
    public IReadOnlyList<Account> Accounts { get; init => field = value ?? []; } = [];
}
