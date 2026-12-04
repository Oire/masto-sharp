using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// A status trending on the server as its moderators see it
/// (<see cref="AdminTrendsApi.GetStatusesAsync"/>): everything a <see cref="Status"/> has, and
/// whether it waits for review.
/// </summary>
public sealed record AdminTrendsStatus: Status {
    /// <summary>
    /// Gets whether the status waits for a moderator to allow or refuse its trending;
    /// <see langword="false"/> when the server did not say.
    /// </summary>
    public bool RequiresReview { get; init; }
}
