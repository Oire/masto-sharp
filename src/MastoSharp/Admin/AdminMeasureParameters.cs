namespace Oire.MastoSharp.Admin;

/// <summary>
/// What the measures read by <see cref="AdminMetricsApi.GetMeasuresAsync"/> need beyond their keys
/// and period: the hashtag or the server some keys are about.
/// </summary>
public sealed record AdminMeasureParameters {
    /// <summary>
    /// Gets the ID of the hashtag that <see cref="AdminMeasureKey.TagAccounts"/>,
    /// <see cref="AdminMeasureKey.TagUses"/> and <see cref="AdminMeasureKey.TagServers"/> are about
    /// (<c>tag_accounts[id]</c> and the others), which they need; <see langword="null"/> (the
    /// default) otherwise.
    /// </summary>
    public string? TagId { get; init; }

    /// <summary>
    /// Gets the domain of the server that the keys starting with <c>instance_</c>
    /// (<see cref="AdminMeasureKey.InstanceAccounts"/> and the others) are about
    /// (<c>instance_accounts[domain]</c> and the others), which they need; <see langword="null"/>
    /// (the default) otherwise.
    /// </summary>
    public string? Domain { get; init; }
}
