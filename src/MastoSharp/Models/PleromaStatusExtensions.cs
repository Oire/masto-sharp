using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The <c>pleroma</c> object Akkoma, Pleroma and Mitra put on a status, as the wire has it, for
/// <see cref="Status"/> to read its fields into public properties of its own. It is written back
/// as it was read, so a status round-trips; the members it does not hold are ignored, as unknown
/// members are everywhere.
/// </summary>
internal sealed record PleromaStatusExtensions {
    private const string PlainText = "text/plain";

    /// <summary>
    /// Gets the reactions to the status (<c>pleroma.emoji_reactions</c>), or <see langword="null"/>
    /// when the object has none.
    /// </summary>
    public IReadOnlyList<EmojiReaction>? EmojiReactions { get; init; }

    /// <summary>Gets the ID of the status's thread (a number on Pleroma), as a string.</summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string? ConversationId { get; init; }

    /// <summary>Gets the ID of the user's private conversation the status is in, as a string.</summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string? DirectConversationId { get; init; }

    /// <summary>Gets the handle of the account the status replies to.</summary>
    public string? InReplyToAccountAcct { get; init; }

    /// <summary>Gets the other forms of the content, by MIME type (<c>text/plain</c>).</summary>
    public Dictionary<string, string?>? Content { get; init; }

    /// <summary>Gets the other forms of the content warning, by MIME type (<c>text/plain</c>).</summary>
    public Dictionary<string, string?>? SpoilerText { get; init; }

    /// <summary>
    /// Gets when the status deletes itself, as sent: a time, <c>null</c>, or, the documentation
    /// says, an empty string when it does not.
    /// </summary>
    public string? ExpiresAt { get; init; }

    /// <summary>Gets whether the user may see the status this one replies to.</summary>
    public bool? ParentVisible { get; init; }

    /// <summary>Gets when the author pinned the status, as sent.</summary>
    public string? PinnedAt { get; init; }

    /// <summary>
    /// Gets the quoted status, as a full status (Pleroma before it took up Mastodon's quotes), read
    /// through the public context by <see cref="Status"/>.
    /// </summary>
    public JsonElement? Quote { get; init; }

    /// <summary>Gets the quoted status's ID.</summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string? QuoteId { get; init; }

    /// <summary>Gets whether the user may see the quoted status.</summary>
    public bool? QuoteVisible { get; init; }

    /// <summary>Gets the plain-text form of the content, or null.</summary>
    [JsonIgnore]
    public string? PlainTextContent => Content?.GetValueOrDefault(PlainText);

    /// <summary>Gets the plain-text form of the content warning, or null.</summary>
    [JsonIgnore]
    public string? PlainTextSpoilerText => SpoilerText?.GetValueOrDefault(PlainText);

    /// <summary>Reads a time the object sent as a string, an empty or unreadable one as null.</summary>
    public static DateTimeOffset? ParseTime(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
            ? time
            : null;
}
