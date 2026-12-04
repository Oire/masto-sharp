namespace Oire.MastoSharp.Admin;

/// <summary>
/// Qualitative data about the server for one key, such as its most used languages
/// (<see cref="AdminMetricsApi.GetDimensionsAsync"/>). Mastodon 3.5.
/// </summary>
public sealed record AdminDimension {
    /// <summary>Gets which data this is.</summary>
    public AdminDimensionKey Key { get; init; }

    /// <summary>Gets the items, the largest first. Empty when the server sent none.</summary>
    public IReadOnlyList<AdminDimensionData> Data { get; init => field = value ?? []; } = [];
}
