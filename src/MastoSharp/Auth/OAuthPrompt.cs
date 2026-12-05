using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// What the server's authorization page shows first (OpenID Connect's <c>prompt</c>), set through
/// <see cref="AuthorizationParameters.Prompt"/>. Mastodon 5.0 (<see cref="Servers.ServerFeature.OAuthSignUp"/>);
/// <see cref="AuthorizationServerMetadata.PromptValuesSupported"/> lists the values a server takes.
/// An open set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>create</c>, or <see langword="null"/> when there is none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<OAuthPrompt>))]
public readonly record struct OAuthPrompt(string? Value): IOpenEnum<OAuthPrompt> {
    /// <summary>
    /// The server's sign-up form instead of its sign-in form, so a new user creates an account and
    /// authorizes the app in one go. A user who is already signed in is asked to sign out first.
    /// </summary>
    public static OAuthPrompt Create { get; } = new("create");

    /// <summary>
    /// The sign-in form even when the user is already signed in, after signing out first.
    /// </summary>
    public static OAuthPrompt Login { get; } = new("login");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static OAuthPrompt IOpenEnum<OAuthPrompt>.FromValue(string value) => new(value);
}
