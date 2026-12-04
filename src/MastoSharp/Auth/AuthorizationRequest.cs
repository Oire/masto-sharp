using System.Text;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// One authorization, from <see cref="MastodonAuthorization.CreateAuthorizationRequest"/>: the
/// address to open in the user's browser, and what exchanging the code needs afterwards. Use it
/// once; <see cref="MastodonJsonContext"/> serializes it, for an app that has to keep it while the
/// user is in the browser.
/// </summary>
/// <remarks>
/// <see cref="ToString"/> leaves the PKCE verifier out.
/// </remarks>
public sealed record AuthorizationRequest {
    /// <summary>
    /// Gets the redirect URI that has the server show the code for the user to copy, instead of
    /// redirecting anywhere (<c>urn:ietf:wg:oauth:2.0:oob</c>). Pass what the user pastes to
    /// <see cref="MastodonAuthorization.ParseCode"/>.
    /// </summary>
    public static Uri OutOfBandRedirectUri { get; } = new("urn:ietf:wg:oauth:2.0:oob");

    /// <summary>Gets the address of the authorization page, to open in the user's browser.</summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// Gets the random <c>state</c> the redirect must carry back, which
    /// <see cref="LoopbackRedirectListener.WaitForCodeAsync"/> checks.
    /// </summary>
    public required string State { get; init; }

    /// <summary>
    /// Gets the PKCE verifier that exchanging the code sends, or <see langword="null"/> when the
    /// request sent no challenge (the server's metadata does not list <c>S256</c>). A secret.
    /// </summary>
    public string? CodeVerifier { get; init; }

    /// <summary>Gets the redirect URI the request names, which exchanging the code sends again.</summary>
    public required Uri RedirectUri { get; init; }

    /// <summary>Gets the address of the token endpoint the code is exchanged at.</summary>
    public required Uri TokenEndpoint { get; init; }

    private bool PrintMembers(StringBuilder builder) {
        builder.Append($"{nameof(Url)} = {Url}, {nameof(State)} = {State}, ");
        builder.Append($"{nameof(RedirectUri)} = {RedirectUri}, {nameof(TokenEndpoint)} = {TokenEndpoint}");

        return true;
    }
}
