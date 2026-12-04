namespace Oire.MastoSharp.Api;

/// <summary>
/// How to follow an account, for <see cref="AccountsApi.FollowAsync"/>. A member left
/// <see langword="null"/> is not sent, so the server's default applies, or, when the user already
/// follows the account, the setting stays as it is.
/// </summary>
public sealed record FollowParameters {
    /// <summary>
    /// Gets whether the account's reblogs (boosts) show in the user's home timeline
    /// (<c>reblogs</c>), or <see langword="null"/> (the default) for the server's default, which
    /// is <see langword="true"/> on Mastodon.
    /// </summary>
    public bool? Reblogs { get; init; }

    /// <summary>
    /// Gets whether the user is notified when the account posts (<c>notify</c>), or
    /// <see langword="null"/> (the default) for the server's default, which is
    /// <see langword="false"/> on Mastodon. Mastodon 3.3
    /// (<see cref="Servers.ServerFeature.FollowNotify"/>).
    /// </summary>
    public bool? Notify { get; init; }

    /// <summary>
    /// Gets the languages, as ISO 639-1 codes, of the account's posts to receive in the home
    /// timeline (<c>languages</c>), or <see langword="null"/> (the default) for every language.
    /// Mastodon 4.0 (<see cref="Servers.ServerFeature.FollowLanguages"/>).
    /// </summary>
    public IReadOnlyList<string>? Languages { get; init; }

    internal FollowBody ToBody() => new() { Reblogs = Reblogs, Notify = Notify, Languages = Languages };
}
