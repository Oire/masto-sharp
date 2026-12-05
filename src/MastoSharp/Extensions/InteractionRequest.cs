using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// An interaction with one of the user's posts that its interaction policy holds for the user's
/// approval (<see cref="InteractionPolicyRule.ManualApproval"/>): a favorite, a reply or a reblog,
/// pending, accepted or rejected. GoToSocial's, not Mastodon's
/// (<see cref="Servers.ServerFeature.InteractionPolicies"/>). Reached through
/// <see cref="InteractionRequestsApi"/>.
/// </summary>
public sealed record InteractionRequest {
    /// <summary>Gets the request's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets what kind of interaction it is.</summary>
    public InteractionRequestType Type { get; init; }

    /// <summary>Gets when the interaction was made.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets the account that made the interaction.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the user's post the interaction is with.</summary>
    public Status Status { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the reply waiting for approval, for an interaction of the type
    /// <see cref="InteractionRequestType.Reply"/>; otherwise <see langword="null"/>.
    /// </summary>
    public Status? Reply { get; init; }

    /// <summary>Gets when the user accepted the interaction, or <see langword="null"/> while they have not.</summary>
    public DateTimeOffset? AcceptedAt { get; init; }

    /// <summary>Gets when the user rejected the interaction, or <see langword="null"/> while they have not.</summary>
    public DateTimeOffset? RejectedAt { get; init; }
}
