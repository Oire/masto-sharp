using System.Text;
using System.Text.Json;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A stream to subscribe to (<see cref="StreamingConnection.SubscribeAsync"/>): the user's own, a
/// public one, a hashtag's or a list's. Two stream names are equal when they name the same stream.
/// </summary>
public sealed record StreamName {
    private const string HashtagName = "hashtag";
    private const string HashtagLocalName = "hashtag:local";
    private const string ListName = "list";

    private StreamName(string name, string? tag = null, string? listId = null) {
        Name = name;
        Tag = tag;
        ListId = listId;
    }

    /// <summary>
    /// Gets everything for the signed-in user (<c>user</c>): the home timeline's new and edited
    /// posts, deletions, notifications, filter changes and private conversations.
    /// </summary>
    public static StreamName User { get; } = new("user");

    /// <summary>Gets the signed-in user's notifications alone (<c>user:notification</c>).</summary>
    public static StreamName UserNotification { get; } = new("user:notification");

    /// <summary>Gets the federated timeline: every public post the server knows (<c>public</c>).</summary>
    public static StreamName Public { get; } = new("public");

    /// <summary>Gets the federated timeline's posts with media alone (<c>public:media</c>).</summary>
    public static StreamName PublicMedia { get; } = new("public:media");

    /// <summary>Gets the local timeline: the server's own public posts (<c>public:local</c>).</summary>
    public static StreamName PublicLocal { get; } = new("public:local");

    /// <summary>Gets the local timeline's posts with media alone (<c>public:local:media</c>).</summary>
    public static StreamName PublicLocalMedia { get; } = new("public:local:media");

    /// <summary>Gets the public posts from other servers alone (<c>public:remote</c>).</summary>
    public static StreamName PublicRemote { get; } = new("public:remote");

    /// <summary>Gets the public posts from other servers with media alone (<c>public:remote:media</c>).</summary>
    public static StreamName PublicRemoteMedia { get; } = new("public:remote:media");

    /// <summary>Gets the user's private conversations (<c>direct</c>).</summary>
    public static StreamName Direct { get; } = new("direct");

    /// <summary>
    /// Gets the user's chat messages in Pleroma's chats (<c>user:pleroma_chat</c>), each a
    /// <see cref="Extensions.ChatUpdateEvent"/>. Pleroma's, not Mastodon's
    /// (<see cref="Servers.ServerFeature.Chats"/>).
    /// </summary>
    public static StreamName UserPleromaChat { get; } = new("user:pleroma_chat");

    /// <summary>
    /// Gets the stream's name on the wire, such as <c>user</c>, <c>public:local</c> or
    /// <c>hashtag</c>.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the hashtag of a <see cref="Hashtag"/> or <see cref="HashtagLocal"/> stream, without
    /// <c>#</c>, otherwise <see langword="null"/>.
    /// </summary>
    public string? Tag { get; }

    /// <summary>Gets the list of a <see cref="List"/> stream, otherwise <see langword="null"/>.</summary>
    public string? ListId { get; }

    /// <summary>Gets a hashtag's public posts (<c>hashtag</c>).</summary>
    /// <param name="tag">The hashtag, with or without a leading <c>#</c>.</param>
    /// <returns>The stream.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag"/> is empty.</exception>
    public static StreamName Hashtag(string tag) => new(HashtagName, tag: NormalizeTag(tag));

    /// <summary>Gets a hashtag's public posts from the server's own users alone (<c>hashtag:local</c>).</summary>
    /// <param name="tag">The hashtag, with or without a leading <c>#</c>.</param>
    /// <returns>The stream.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag"/> is empty.</exception>
    public static StreamName HashtagLocal(string tag) => new(HashtagLocalName, tag: NormalizeTag(tag));

    /// <summary>Gets the posts of one of the user's lists (<c>list</c>).</summary>
    /// <param name="listId">The list's ID.</param>
    /// <returns>The stream.</returns>
    /// <exception cref="ArgumentException"><paramref name="listId"/> is empty.</exception>
    public static StreamName List(string listId) {
        ArgumentException.ThrowIfNullOrWhiteSpace(listId);

        return new(ListName, listId: listId);
    }

    /// <summary>Returns the stream's name on the wire, with its hashtag or list, such as <c>hashtag cats</c>.</summary>
    /// <returns>The name.</returns>
    public override string ToString() => Parameter is { } parameter ? $"{Name} {parameter}" : Name;

    /// <summary>Gets the hashtag or the list ID, whichever the stream has.</summary>
    internal string? Parameter => Tag ?? ListId;

    /// <summary>
    /// Gets the stream as a streaming message's <c>stream</c> array gives it: the name, then the
    /// hashtag or list.
    /// </summary>
    internal IReadOnlyList<string> ToWireNames() => Parameter is { } parameter ? [Name, parameter] : [Name];

    /// <summary>Writes a multiplexed <c>subscribe</c> or <c>unsubscribe</c> message for the stream.</summary>
    internal string ToMessage(string type) {
        using var buffer = new MemoryStream();

        using (var writer = new Utf8JsonWriter(buffer)) {
            writer.WriteStartObject();
            writer.WriteString("type", type);
            writer.WriteString("stream", Name);

            if (Tag is not null) {
                writer.WriteString("tag", Tag);
            }

            if (ListId is not null) {
                writer.WriteString("list", ListId);
            }

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// Writes the query that names the stream on a socket of its own: <c>stream=…</c>, with its
    /// <c>tag</c> or <c>list</c>.
    /// </summary>
    internal string ToQuery() {
        var query = "stream=" + Uri.EscapeDataString(Name);

        if (Tag is not null) {
            query += "&tag=" + Uri.EscapeDataString(Tag);
        }

        if (ListId is not null) {
            query += "&list=" + Uri.EscapeDataString(ListId);
        }

        return query;
    }

    private static string NormalizeTag(string tag) {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        var normalized = tag.StartsWith('#') ? tag[1..] : tag;

        return string.IsNullOrWhiteSpace(normalized)
            ? throw new ArgumentException("The hashtag must not be empty.", nameof(tag))
            : normalized;
    }
}
