using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// A site whose links may trend on the server, as its moderators review it
/// (<see cref="AdminTrendsApi.GetLinkPublishersAsync"/>). Mastodon 4.2
/// (<see cref="Servers.ServerFeature.AdminTrendsReview"/>).
/// </summary>
public sealed record AdminLinkPublisher {
    /// <summary>
    /// Gets the publisher's ID on the server: a string, though Mastodon sends a number, which it is
    /// read from.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the publisher's domain.</summary>
    public string Domain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether a moderator allowed the publisher's links to trend.</summary>
    public bool Trendable { get; init; }

    /// <summary>
    /// Gets when a moderator last allowed or refused the publisher, or <see langword="null"/> when
    /// no one has.
    /// </summary>
    public DateTimeOffset? ReviewedAt { get; init; }

    /// <summary>
    /// Gets when the publisher was last put up for review, or <see langword="null"/> when it never
    /// was.
    /// </summary>
    public DateTimeOffset? RequestedReviewAt { get; init; }

    /// <summary>Gets whether the publisher waits for a moderator to allow or refuse it.</summary>
    public bool RequiresReview { get; init; }
}
