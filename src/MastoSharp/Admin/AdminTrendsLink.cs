using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// A link trending on the server as its moderators see it (<see cref="AdminTrendsApi.GetLinksAsync"/>):
/// everything a <see cref="PreviewCard"/> has, the link's history as a <see cref="TrendsLink"/>
/// has it, its ID, and whether it waits for review.
/// </summary>
public sealed record AdminTrendsLink: PreviewCard {
    /// <summary>
    /// Gets the link's ID on the server, for <see cref="AdminTrendsApi.ApproveLinkAsync"/> and
    /// <see cref="AdminTrendsApi.RejectLinkAsync"/>: a string, though Mastodon sends a number,
    /// which it is read from. Empty when the server sent none.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets how much the link was shared on each recent day (usually the past week), newest
    /// first. Empty when the server sent none.
    /// </summary>
    public IReadOnlyList<TrendsLinkHistory> History { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether the link waits for a moderator to allow or refuse its trending;
    /// <see langword="false"/> when the server did not say.
    /// </summary>
    public bool RequiresReview { get; init; }
}
