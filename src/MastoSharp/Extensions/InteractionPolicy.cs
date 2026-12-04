using System.Text.Json.Serialization;
using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// Who may favorite, reply to and reblog (boost) a post: GoToSocial's interaction policies, not
/// Mastodon's (<see cref="Servers.ServerFeature.InteractionPolicies"/>). A post's own is
/// <see cref="Models.Status.InteractionPolicy"/>; one is given when posting
/// (<see cref="Api.PostStatusParameters.InteractionPolicy"/>), or the user's default for the post's
/// visibility applies (<see cref="InteractionPoliciesApi"/>).
/// </summary>
public sealed record InteractionPolicy {
    /// <summary>
    /// Gets who may favorite the post (like it, in Mastodon 5.0's interface). On the wire the name
    /// spells the word the British way, as GoToSocial's API does.
    /// </summary>
    [JsonPropertyName(WireNames.CanFavorite)]
    public InteractionPolicyRule CanFavorite { get; init => field = value ?? new(); } = new();

    /// <summary>Gets who may reply to the post.</summary>
    public InteractionPolicyRule CanReply { get; init => field = value ?? new(); } = new();

    /// <summary>Gets who may reblog (boost) the post.</summary>
    public InteractionPolicyRule CanReblog { get; init => field = value ?? new(); } = new();

    internal InteractionPolicyBody ToBody() => new() {
        CanFavorite = CanFavorite.ToBody(),
        CanReply = CanReply.ToBody(),
        CanReblog = CanReblog.ToBody(),
    };
}
