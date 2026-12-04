namespace Oire.MastoSharp.Extensions;

/// <summary>
/// The forms an emoji takes in reactions: servers write a custom emoji's shortcode with colons or
/// without, a remote one with its server in the name or apart from it, and a local one, on
/// Misskey's descendants, with <c>@.</c>. The library writes every name one way (a Unicode emoji
/// as it is, a shortcode bare, <c>shortcode@server</c> for a remote one) and turns it into the
/// form each server's path takes.
/// </summary>
internal static class ReactionEmoji {
    private const string LocalHostSuffix = "@.";
    private const string VariationSelector16 = "️";

    /// <summary>
    /// Gets an emoji without the colons around a shortcode and without the <c>@.</c> of a local
    /// custom emoji; empty when nothing else is left.
    /// </summary>
    public static string ToBare(string emoji) {
        var bare = emoji.Trim();

        if (bare.Length > 2 && bare[0] == ':' && bare[^1] == ':') {
            bare = bare[1..^1];
        }

        if (bare.EndsWith(LocalHostSuffix, StringComparison.Ordinal)) {
            bare = bare[..^LocalHostSuffix.Length];
        }

        return bare;
    }

    /// <summary>
    /// Gets whether a bare emoji is a custom emoji's shortcode: shortcodes and server names are
    /// ASCII, and every Unicode emoji has a character beyond it (a keycap's included).
    /// </summary>
    public static bool IsShortcode(string bare) => bare.All(char.IsAscii);

    /// <summary>
    /// Gets the form of an emoji a server's reaction path takes: a shortcode bare on Fedibird
    /// (<c>blobcat</c>, <c>blobcat@example.org</c>) and in colons elsewhere (<c>:blobcat:</c>),
    /// as Akkoma, Pleroma and Misskey's descendants write custom emoji; a Unicode emoji as it is.
    /// Not yet escaped.
    /// </summary>
    public static string ForPath(string emoji, ReactionApiStyle style) {
        var bare = ToBare(emoji);

        return style == ReactionApiStyle.Fedibird || !IsShortcode(bare) ? bare : $":{bare}:";
    }

    /// <summary>
    /// Gets a reaction's name as the library writes it: bare, with the server a remote custom
    /// emoji comes from when the server sent it apart (Fedibird's <c>domain</c>).
    /// </summary>
    public static string ToName(string name, string? domain) {
        var bare = ToBare(name);

        return !string.IsNullOrEmpty(domain) && IsShortcode(bare) && !bare.Contains('@')
            ? $"{bare}@{domain}"
            : bare;
    }

    /// <summary>
    /// Gets whether two emoji are the same, whatever form each is in and whether a Unicode emoji
    /// carries its emoji presentation selector (<c>❤</c> and <c>❤️</c>).
    /// </summary>
    public static bool AreSame(string name, string emoji) =>
        string.Equals(Key(name), Key(emoji), StringComparison.Ordinal);

    /// <summary>Gets the key that <see cref="AreSame"/> compares.</summary>
    public static string Key(string emoji) => ToBare(emoji).Replace(VariationSelector16, string.Empty, StringComparison.Ordinal);

    /// <summary>
    /// Gets a status's reactions with their names written as the library writes them; empty for
    /// <see langword="null"/>.
    /// </summary>
    public static IReadOnlyList<EmojiReaction> Normalize(IReadOnlyList<EmojiReaction>? reactions) {
        if (reactions is null || reactions.Count == 0) {
            return [];
        }

        var normalized = new EmojiReaction[reactions.Count];

        for (var i = 0; i < reactions.Count; i++) {
            var reaction = reactions[i];
            var name = ToName(reaction.Name, reaction.Domain);
            normalized[i] = name == reaction.Name ? reaction : reaction with { Name = name };
        }

        return normalized;
    }
}
