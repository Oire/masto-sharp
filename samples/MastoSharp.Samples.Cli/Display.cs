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

        if (shown.MediaAttachments.Count > 0) {
            Console.WriteLine($"  Attachments: {shown.MediaAttachments.Count}");
        }
    }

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
