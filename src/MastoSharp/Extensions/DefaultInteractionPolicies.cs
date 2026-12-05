namespace Oire.MastoSharp.Extensions;

/// <summary>
/// The user's default interaction policy for each visibility of a post, which a new post of that
/// visibility gets unless it is given its own: GoToSocial's, not Mastodon's
/// (<see cref="Servers.ServerFeature.InteractionPolicies"/>). Read and changed through
/// <see cref="InteractionPoliciesApi"/>.
/// </summary>
public sealed record DefaultInteractionPolicies {
    /// <summary>
    /// Gets the policy of a direct post, or <see langword="null"/> when the server sent none. On an
    /// update, <see langword="null"/> (the default) puts the server's own default back.
    /// </summary>
    public InteractionPolicy? Direct { get; init; }

    /// <summary>
    /// Gets the policy of a followers-only post, or <see langword="null"/> when the server sent
    /// none. On an update, <see langword="null"/> (the default) puts the server's own default back.
    /// </summary>
    public InteractionPolicy? Private { get; init; }

    /// <summary>
    /// Gets the policy of an unlisted post, or <see langword="null"/> when the server sent none. On
    /// an update, <see langword="null"/> (the default) puts the server's own default back.
    /// </summary>
    public InteractionPolicy? Unlisted { get; init; }

    /// <summary>
    /// Gets the policy of a public post, or <see langword="null"/> when the server sent none. On an
    /// update, <see langword="null"/> (the default) puts the server's own default back.
    /// </summary>
    public InteractionPolicy? Public { get; init; }

    internal DefaultInteractionPoliciesBody ToBody() => new() {
        Direct = Direct?.ToBody(),
        Private = Private?.ToBody(),
        Unlisted = Unlisted?.ToBody(),
        Public = Public?.ToBody(),
    };
}
