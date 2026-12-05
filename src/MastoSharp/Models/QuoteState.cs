using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Where a quote stands: whether the quoted account accepted it, and whether the user may see
/// it. An open set: a value the library does not know is kept as the server sent it, and
/// round-trips; Mastodon's documentation asks that it be treated as <see cref="Unauthorized"/>,
/// and <see cref="IsDisplayable"/> does so.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>accepted</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<QuoteState>))]
public readonly record struct QuoteState(string? Value): IOpenEnum<QuoteState> {
    /// <summary>The quoted account has not answered yet; the quote is not shown until it does.</summary>
    public static QuoteState Pending { get; } = new("pending");

    /// <summary>The quote was accepted and can be shown.</summary>
    public static QuoteState Accepted { get; } = new("accepted");

    /// <summary>The quoted account refused the quote.</summary>
    public static QuoteState Rejected { get; } = new("rejected");

    /// <summary>The quoted account accepted the quote, then withdrew its consent.</summary>
    public static QuoteState Revoked { get; } = new("revoked");

    /// <summary>The quote was accepted, but the quoted status has since been deleted.</summary>
    public static QuoteState Deleted { get; } = new("deleted");

    /// <summary>The quote was accepted, but the user is not allowed to see the quoted status.</summary>
    public static QuoteState Unauthorized { get; } = new("unauthorized");

    /// <summary>The quote was accepted, but the user blocked the quoted account. Mastodon 4.5.</summary>
    public static QuoteState BlockedAccount { get; } = new("blocked_account");

    /// <summary>
    /// The quote was accepted, but the user blocked the quoted account's domain. Mastodon 4.5.
    /// </summary>
    public static QuoteState BlockedDomain { get; } = new("blocked_domain");

    /// <summary>The quote was accepted, but the user muted the quoted account. Mastodon 4.5.</summary>
    public static QuoteState MutedAccount { get; } = new("muted_account");

    /// <summary>
    /// Gets whether the quoted status can be shown: true for <see cref="Accepted"/>, and for
    /// <see cref="BlockedAccount"/>, <see cref="BlockedDomain"/> and <see cref="MutedAccount"/>,
    /// which Mastodon's own interface shows behind a notice. False for every other state, an
    /// unknown one included.
    /// </summary>
    public bool IsDisplayable => this == Accepted || this == BlockedAccount || this == BlockedDomain
        || this == MutedAccount;

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static QuoteState IOpenEnum<QuoteState>.FromValue(string value) => new(value);
}
