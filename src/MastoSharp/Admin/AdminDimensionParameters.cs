namespace Oire.MastoSharp.Admin;

/// <summary>
/// What the dimensions read by <see cref="AdminMetricsApi.GetDimensionsAsync"/> need beyond their
/// keys and period: how many items, and the hashtag or the server some keys are about.
/// </summary>
public sealed record AdminDimensionParameters {
    /// <summary>
    /// Gets how many items to read for each key that has a list (<c>limit</c>), or
    /// <see langword="null"/> (the default) for the server's default.
    /// </summary>
    public int? Limit { get; init; }

    /// <summary>
    /// Gets the ID of the trending hashtag that <see cref="AdminDimensionKey.TagServers"/> and
    /// <see cref="AdminDimensionKey.TagLanguages"/> are about (<c>tag_servers[id]</c> and
    /// <c>tag_languages[id]</c>), which they need; <see langword="null"/> (the default) otherwise.
    /// </summary>
    public string? TagId { get; init; }

    /// <summary>
    /// Gets the domain of the server that <see cref="AdminDimensionKey.InstanceAccounts"/> and
    /// <see cref="AdminDimensionKey.InstanceLanguages"/> are about (<c>instance_accounts[domain]</c>
    /// and <c>instance_languages[domain]</c>), which they need; <see langword="null"/> (the
    /// default) otherwise.
    /// </summary>
    public string? Domain { get; init; }
}
