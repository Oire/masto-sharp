namespace Oire.MastoSharp.Models;

/// <summary>
/// A link trending on the server (<see cref="Api.TrendsApi.GetLinksAsync"/>): everything a
/// <see cref="PreviewCard"/> has, and how much the link was shared on each recent day.
/// </summary>
public sealed record TrendsLink: PreviewCard {
    /// <summary>
    /// Gets how much the link was shared on each recent day (usually the past week), newest
    /// first. Empty when the server sent none.
    /// </summary>
    public IReadOnlyList<TrendsLinkHistory> History { get; init => field = value ?? []; } = [];
}
