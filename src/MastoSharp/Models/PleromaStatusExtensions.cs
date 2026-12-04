using Oire.MastoSharp.Extensions;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The <c>pleroma</c> object Akkoma, Pleroma and Mitra put on a status, as the wire has it, for
/// <see cref="Status"/> to read its fields into public properties of its own. It is written back
/// as it was read, so a status round-trips; the members it does not hold are ignored, as unknown
/// members are everywhere.
/// </summary>
internal sealed record PleromaStatusExtensions {
    /// <summary>
    /// Gets the reactions to the status (<c>pleroma.emoji_reactions</c>), or <see langword="null"/>
    /// when the object has none.
    /// </summary>
    public IReadOnlyList<EmojiReaction>? EmojiReactions { get; init; }
}
