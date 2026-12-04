namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/featured_tags</c>: the hashtag to feature
/// (<c>{"name": …}</c>).
/// </summary>
internal sealed record FeaturedTagBody {
    public string Name { get; init; } = string.Empty;
}
