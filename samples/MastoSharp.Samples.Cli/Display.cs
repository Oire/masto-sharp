using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Samples.Cli;

/// <summary>Prints posts as plain lines.</summary>
internal static partial class Display {
    /// <summary>
    /// Prints a post: its author, its time and its text. A boost prints the booster and the
    /// boosted post.
    /// </summary>
    public static void PrintStatus(Status status) {
        var shown = status.Reblog ?? status;
        var time = shown.CreatedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        var boost = status.Reblog is null ? "" : $"{Author(status.Account)} boosted ";

        Console.WriteLine($"{boost}{Author(shown.Account)}, {time}, {shown.Id}:");

        if (shown.SpoilerText.Length > 0) {
            Console.WriteLine($"  Content warning: {shown.SpoilerText}");
        }

        var text = StripTags(shown.Content);

        if (text.Length > 0) {
            Console.WriteLine($"  {text}");
        }

        // Each attachment with its description, the text alternative its author wrote: in a
        // terminal read by a screen reader, the only way to know what an image shows.
        foreach (var attachment in shown.MediaAttachments) {
            var kind = AttachmentKind(attachment.Type);

            Console.WriteLine(string.IsNullOrWhiteSpace(attachment.Description)
                ? $"  {kind}, no description"
                : $"  {kind}: {attachment.Description}");
        }
    }

    private static string AttachmentKind(MediaType type) =>
        type == MediaType.Image ? "Image"
        : type == MediaType.Gifv ? "Animated image"
        : type == MediaType.Video ? "Video"
        : type == MediaType.Audio ? "Audio"
        : "Attachment";

    /// <summary>
    /// Turns a post's HTML into one line of text, crudely: paragraph and line breaks become
    /// spaces, every other tag goes, and entities are decoded. Good enough to show, never to
    /// edit or to post back.
    /// </summary>
    public static string StripTags(string html) {
        var spaced = BreakPattern().Replace(html, " ");
        var text = WebUtility.HtmlDecode(TagPattern().Replace(spaced, ""));

        return WhiteSpacePattern().Replace(text, " ").Trim();
    }

    private static string Author(Account account) =>
        account.DisplayName.Length > 0 ? $"{account.DisplayName} (@{account.Acct})" : $"@{account.Acct}";

    [GeneratedRegex("<br\\s*/?>|</p>", RegexOptions.IgnoreCase)]
    private static partial Regex BreakPattern();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagPattern();

    [GeneratedRegex("\\s+")]
    private static partial Regex WhiteSpacePattern();
}
