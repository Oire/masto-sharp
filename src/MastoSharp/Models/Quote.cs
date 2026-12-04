using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The status a status quotes, and where the quote stands. Mastodon 4.4
/// (<see cref="Servers.ServerFeature.QuotesRead"/>).
/// </summary>
/// <remarks>
/// Mastodon sends a quote in one of two forms: a full one, with the quoted status, or a shallow
/// one, with only its ID (inside a status that is itself quoted, for example). Both read into
/// this one type: <see cref="QuotedStatusId"/> is filled from whichever form came, and
/// <see cref="QuotedStatus"/> only from the full one.
/// </remarks>
[JsonConverter(typeof(QuoteConverter))]
public sealed record Quote {
    /// <summary>
    /// Gets where the quote stands. <see cref="QuoteState.IsDisplayable"/> says whether the quoted
    /// status can be shown.
    /// </summary>
    public QuoteState State { get; init; }

    /// <summary>
    /// Gets the quoted status, or <see langword="null"/> when the server sent the shallow form, or
    /// sent none because the state does not allow it to be shown.
    /// </summary>
    public Status? QuotedStatus { get; init; }

    /// <summary>
    /// Gets the quoted status's ID, from either form, or <see langword="null"/> when the server
    /// sent none because the state does not allow it to be shown.
    /// </summary>
    public string? QuotedStatusId { get; init; }
}
