namespace Oire.MastoSharp.Auth;

/// <summary>
/// A sign-in did not end with an authorization code: the user refused (<c>access_denied</c>), the
/// server reported another error in the redirect, the redirect's <c>state</c> did not match the
/// request's, or the redirect or the pasted text carried no code.
/// </summary>
/// <remarks>
/// Its message never contains an authorization code or any other secret.
/// </remarks>
public sealed class OAuthAuthorizationException: MastodonException {
    /// <summary>Initializes the exception.</summary>
    /// <param name="message">What went wrong, in plain English for developers.</param>
    /// <param name="error">
    /// The OAuth <c>error</c> the server sent, such as <c>access_denied</c>, or
    /// <see langword="null"/> when the failure was found on this side.
    /// </param>
    /// <param name="errorDescription">
    /// The server's <c>error_description</c>, or <see langword="null"/> when it sent none.
    /// </param>
    public OAuthAuthorizationException(string message, string? error, string? errorDescription) : base(message) {
        Error = error;
        ErrorDescription = errorDescription;
    }

    /// <summary>
    /// Gets the OAuth <c>error</c> the server sent, such as <c>access_denied</c> when the user
    /// refused, or <see langword="null"/> when the failure was found on this side (a <c>state</c>
    /// that does not match, no code).
    /// </summary>
    public string? Error { get; }

    /// <summary>Gets the server's <c>error_description</c>, or <see langword="null"/> when it sent none.</summary>
    public string? ErrorDescription { get; }

    /// <summary>Gets whether the user refused to authorize the app (<c>access_denied</c>).</summary>
    public bool IsAccessDenied => string.Equals(Error, "access_denied", StringComparison.Ordinal);
}
