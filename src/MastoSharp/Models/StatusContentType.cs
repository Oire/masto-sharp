using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A post format: the MIME type a server accepts for a post's source text (<c>content_type</c>),
/// beyond plain text. An open set: a value the library does not know is kept as the server sent
/// it, and round-trips. <see cref="Servers.ServerInfo.PostFormats"/> lists the ones a server
/// accepts (<see cref="Servers.ServerFeature.PostFormats"/>).
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>text/markdown</c>, or <see langword="null"/> when the server sent
/// none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<StatusContentType>))]
public readonly record struct StatusContentType(string? Value): IOpenEnum<StatusContentType> {
    /// <summary><c>text/plain</c>: Plain text, which every server accepts.</summary>
    public static StatusContentType PlainText { get; } = new("text/plain");

    /// <summary><c>text/markdown</c>: Markdown (GoToSocial, Akkoma, Pleroma, glitch-soc and others).</summary>
    public static StatusContentType Markdown { get; } = new("text/markdown");

    /// <summary><c>text/html</c>: HTML (Akkoma, Pleroma, glitch-soc and others).</summary>
    public static StatusContentType Html { get; } = new("text/html");

    /// <summary><c>text/bbcode</c>: BBCode (Akkoma, Pleroma).</summary>
    public static StatusContentType BBCode { get; } = new("text/bbcode");

    /// <summary><c>text/x.misskeymarkdown</c>: Misskey's Markdown dialect (Akkoma).</summary>
    public static StatusContentType MisskeyMarkdown { get; } = new("text/x.misskeymarkdown");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static StatusContentType IOpenEnum<StatusContentType>.FromValue(string value) => new(value);
}
