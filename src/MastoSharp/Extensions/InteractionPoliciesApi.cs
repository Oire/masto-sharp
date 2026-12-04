using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// The user's default interaction policies, which say who may favorite, reply to and reblog a new
/// post of each visibility: GoToSocial's, not Mastodon's
/// (<see cref="Servers.ServerFeature.InteractionPolicies"/>). Reached through
/// <see cref="MastodonClient.InteractionPolicies"/>.
/// </summary>
public sealed class InteractionPoliciesApi {
    private const string DefaultsPath = "/api/v1/interaction_policies/defaults";

    private readonly MastodonClient client;

    internal InteractionPoliciesApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the user's default interaction policies (<c>GET /api/v1/interaction_policies/defaults</c>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The policy for each visibility.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<DefaultInteractionPolicies> GetDefaultsAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            DefaultsPath, query: null, MastodonJsonContext.Default.DefaultInteractionPolicies, cancellationToken);

    /// <summary>
    /// Changes the user's default interaction policies
    /// (<c>PATCH /api/v1/interaction_policies/defaults</c>). Every visibility is sent: one left
    /// <see langword="null"/> goes back to the server's own default, so to change one, read the
    /// others first (<see cref="GetDefaultsAsync"/>) and send them as they were.
    /// </summary>
    /// <param name="policies">The policy for each visibility.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The policies as they are now.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="policies"/> is <see langword="null"/>.</exception>
    /// <exception cref="MastodonValidationException">The server refused a policy, with the details.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<DefaultInteractionPolicies> UpdateDefaultsAsync(
        DefaultInteractionPolicies policies, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(policies);

        return client.Http.SendJsonAsync(
            HttpMethod.Patch, DefaultsPath, policies.ToBody(), InternalJsonContext.Default.DefaultInteractionPoliciesBody,
            MastodonJsonContext.Default.DefaultInteractionPolicies, cancellationToken);
    }
}
