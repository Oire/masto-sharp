using System.Net;

namespace Oire.MastoSharp;

/// <summary>
/// The server answered, but its response could not be read: the body was not the JSON the call
/// expects, or was empty where an entity was expected.
/// </summary>
public sealed class MastodonResponseException: MastodonException {
    /// <summary>Initializes the exception for a response that could not be read.</summary>
    /// <param name="message">What went wrong, in plain English for developers.</param>
    /// <param name="statusCode">The response's status code.</param>
    /// <param name="bodyExcerpt">The start of the response body, or an empty string.</param>
    /// <param name="innerException">The exception that caused this one, or <see langword="null"/>.</param>
    public MastodonResponseException(
        string message, HttpStatusCode statusCode, string bodyExcerpt, Exception? innerException)
        : base(message, innerException) {
        StatusCode = statusCode;
        BodyExcerpt = bodyExcerpt ?? string.Empty;
    }

    /// <summary>Gets the response's status code.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>
    /// Gets the first 512 characters of the response body, for diagnosing what the server sent.
    /// It is kept out of <see cref="Exception.Message"/>, so logging the exception's message never
    /// logs a response body. It is empty for the responses that carry secrets (an app's registration
    /// and a token, from <see cref="Auth.MastodonAuthorization"/>, and a new account's token, from
    /// <see cref="Api.AccountsApi.RegisterAsync"/>), so logging it never logs a client secret or an
    /// access token.
    /// </summary>
    public string BodyExcerpt { get; }
}
