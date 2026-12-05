namespace Oire.MastoSharp.Auth;

/// <summary>
/// Reads the query of an OAuth redirect (<c>code</c>, <c>state</c>, <c>error</c>,
/// <c>error_description</c>), for <see cref="LoopbackRedirectListener"/> and
/// <see cref="MastodonAuthorization.ParseCode"/>. No message it writes contains the code.
/// </summary>
internal static class OAuthRedirect {
    /// <summary>
    /// Reads the code from a redirect's query, checking the <c>state</c> first when
    /// <paramref name="expectedState"/> is given, for an error redirect too (RFC 6749 4.1.2.1 sends
    /// it back on errors), so that only a redirect of this sign-in can end it.
    /// </summary>
    /// <exception cref="OAuthAuthorizationException">
    /// The query carries a <c>state</c> that does not match (or none), an <c>error</c>, or no code.
    /// </exception>
    public static string ReadCode(string query, string? expectedState) {
        var parameters = Parse(query);

        if (expectedState is not null && !StateMatches(parameters, expectedState)) {
            throw new OAuthAuthorizationException(
                "The redirect's state does not match the authorization request's, so it may not come from this sign-in.",
                error: null, errorDescription: null);
        }

        parameters.TryGetValue("error", out var error);
        parameters.TryGetValue("error_description", out var description);

        if (!string.IsNullOrEmpty(error)) {
            throw new OAuthAuthorizationException(
                string.IsNullOrEmpty(description)
                    ? $"The server refused the authorization: {error}."
                    : $"The server refused the authorization: {error} ({description}).",
                error, string.IsNullOrEmpty(description) ? null : description);
        }

        if (!parameters.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code)) {
            throw new OAuthAuthorizationException(
                "The redirect carries no authorization code.", error: null, errorDescription: null);
        }

        return code;
    }

    /// <summary>Gets whether a redirect's query carries <paramref name="expectedState"/> as its <c>state</c>.</summary>
    public static bool StateMatches(string query, string expectedState) => StateMatches(Parse(query), expectedState);

    /// <summary>
    /// Reads a query string (with or without its leading <c>?</c>) into its parameters, each
    /// name's first value, decoded.
    /// </summary>
    public static Dictionary<string, string> Parse(string query) {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)) {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var name = Decode(separator < 0 ? pair : pair[..separator]);
            var value = separator < 0 ? string.Empty : Decode(pair[(separator + 1)..]);

            parameters.TryAdd(name, value);
        }

        return parameters;
    }

    private static bool StateMatches(Dictionary<string, string> parameters, string expectedState) =>
        parameters.TryGetValue("state", out var state) && string.Equals(state, expectedState, StringComparison.Ordinal);

    private static string Decode(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));
}
