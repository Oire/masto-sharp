using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// One account's reaction in Iceshrimp.NET's list of who reacted to a status
/// (<c>GET /api/v1/statuses/:id/reactions</c>, one item per account, its <c>ChuckyaReactionEntity</c>),
/// which <see cref="ReactionsApi.GetAsync"/> groups by emoji. Never reaches a caller.
/// </summary>
internal sealed record ReactionAccountEntry {
    /// <summary>Gets the emoji the account reacted with.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the account.</summary>
    public Account? Account { get; init; }
}
