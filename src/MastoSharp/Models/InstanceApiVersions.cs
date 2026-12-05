namespace Oire.MastoSharp.Models;

/// <summary>The API versions a server reports (<see cref="Instance.ApiVersions"/>). Mastodon 4.3.</summary>
public sealed record InstanceApiVersions {
    /// <summary>
    /// Gets the version of Mastodon's API the server implements, which rises with each substantial change; <see
    /// langword="null"/> when the server sent none. A better feature gate than the version string.
    /// </summary>
    public int? Mastodon { get; init; }
}
