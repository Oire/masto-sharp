using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The signed-in user's profile as they wrote it, for a profile editor: reading it, changing it,
/// and removing the avatar or the header image. Reached through <see cref="MastodonClient.Profile"/>.
/// </summary>
/// <remarks>
/// <see cref="GetAsync"/> and <see cref="UpdateAsync"/> need Mastodon 4.6
/// (<see cref="ServerFeature.ProfileApi"/>). On other servers, read the profile from
/// <see cref="AccountsApi.VerifyCredentialsAsync"/> (its <see cref="CredentialAccount.Source"/>)
/// and change it with <see cref="AccountsApi.UpdateCredentialsAsync"/>.
/// </remarks>
public sealed class ProfileApi {
    private const string ProfilePath = "/api/v1/profile";

    private readonly MastodonClient client;

    internal ProfileApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the user's profile (<c>GET /api/v1/profile</c>): the bio and the fields as written and
    /// as others see them, the images and their descriptions, and the profile's settings.
    /// Mastodon 4.6 (<see cref="ServerFeature.ProfileApi"/>); on other servers, use
    /// <see cref="AccountsApi.VerifyCredentialsAsync"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The profile.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is missing, expired or revoked.</exception>
    /// <exception cref="MastodonNotFoundException">The server is older than Mastodon 4.6.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Profile> GetAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(ProfilePath, query: null, MastodonJsonContext.Default.Profile, cancellationToken);

    /// <summary>
    /// Changes the user's profile (<c>PATCH /api/v1/profile</c>): only the members given are sent.
    /// As a multipart form when an image is given, within
    /// <see cref="MastodonClientOptions.UploadTimeout"/>; otherwise as JSON. Mastodon 4.6
    /// (<see cref="ServerFeature.ProfileApi"/>); on other servers, use
    /// <see cref="AccountsApi.UpdateCredentialsAsync"/>.
    /// </summary>
    /// <param name="parameters">The changes.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The changed profile.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> changes nothing, has an image with an unreadable stream, an
    /// empty file name or a media type that is not one, or has a field or an attribution domain
    /// that is null.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused a change, such as a field over its length limit or an image it does not
    /// take, with each field's details.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The server is older than Mastodon 4.6.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Profile> UpdateAsync(UpdateProfileParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        if (parameters.IsEmpty) {
            throw new ArgumentException("Give at least one change to the profile.", nameof(parameters));
        }

        ProfileContent.Validate(
            parameters.Avatar, parameters.Header, parameters.Fields, parameters.AttributionDomains, nameof(parameters));

        var hasImage = parameters.Avatar is not null || parameters.Header is not null;
        var content = ProfileContent.Create(
            parameters.ToBody(), InternalJsonContext.Default.UpdateProfileBody, parameters.Avatar, parameters.Header);

        return client.Http.SendAsync(
            HttpMethod.Patch, ProfilePath, query: null, content, MastodonJsonContext.Default.Profile, cancellationToken,
            hasImage ? client.Options.UploadTimeout : null);
    }

    /// <summary>
    /// Removes the user's avatar (<c>DELETE /api/v1/profile/avatar</c>), leaving the server's
    /// default picture. Mastodon 4.2; succeeds when there is no avatar to remove.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user's account, its avatar now the server's default.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is missing, expired or revoked.</exception>
    /// <exception cref="MastodonNotFoundException">The server is older than Mastodon 4.2.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<CredentialAccount> DeleteAvatarAsync(CancellationToken cancellationToken = default) =>
        DeleteImageAsync("avatar", cancellationToken);

    /// <summary>
    /// Removes the user's header image (<c>DELETE /api/v1/profile/header</c>), leaving the
    /// server's default. Mastodon 4.2; succeeds when there is no header to remove.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The user's account, its header now the server's default.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is missing, expired or revoked.</exception>
    /// <exception cref="MastodonNotFoundException">The server is older than Mastodon 4.2.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<CredentialAccount> DeleteHeaderAsync(CancellationToken cancellationToken = default) =>
        DeleteImageAsync("header", cancellationToken);

    private Task<CredentialAccount> DeleteImageAsync(string image, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Delete, $"{ProfilePath}/{image}", query: null, content: null,
            MastodonJsonContext.Default.CredentialAccount, cancellationToken);
}
