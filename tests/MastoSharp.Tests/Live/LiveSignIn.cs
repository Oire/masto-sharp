using System.Net;
using System.Text.RegularExpressions;
using Oire.MastoSharp.Auth;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// Gets a live account's token through the library's own sign-in, so the suite tests it end to
/// end: registers an app with the out-of-band redirect, opens the authorization URL in a
/// cookie-keeping <see cref="HttpClient"/>, posts the server's sign-in form (with its CSRF field
/// where it has one) and its authorization form, takes the code the out-of-band page shows, and
/// exchanges it with <see cref="MastodonAuthorization.ExchangeCodeAsync"/>.
/// </summary>
/// <remarks>
/// The forms are read from the servers' HTML, so a server whose forms change breaks this helper,
/// not the library: each failure names the step it failed at.
/// </remarks>
public static partial class LiveSignIn {
    private const int MaxRedirects = 10;

    /// <summary>Signs in as the account and returns its access token.</summary>
    public static async Task<string> GetTokenAsync(Uri server, string email, string password, OAuthScopes scopes) {
        var authorization = new MastodonAuthorization(LiveServer.ClientOptions);
        var app = await authorization.RegisterAppAsync(server, new AppRegistrationParameters {
            ClientName = "MastoSharp live suite",
            RedirectUris = [AuthorizationRequest.OutOfBandRedirectUri],
            Scopes = scopes,
        });
        var metadata = await authorization.GetServerMetadataAsync(server);
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            server, app, AuthorizationRequest.OutOfBandRedirectUri, scopes, metadata);

        using var browser = new HttpClient(LiveServer.CreateHandler(cookies: true));
        browser.DefaultRequestHeaders.UserAgent.ParseAdd("MastoSharp-live-suite/1.0");

        // 1. The authorization URL, which sends a visitor who is not signed in to the sign-in page.
        var page = await Step("open the authorization URL", () => FollowAsync(browser, request.Url, null));

        // 2. The sign-in form: the one with a password field.
        var signInForm = Step("find the sign-in form", () =>
            HtmlForm.FindAll(page.Html, page.Uri).FirstOrDefault(form => form.HasPassword)
            ?? throw new InvalidOperationException($"No form with a password field at {page.Uri.AbsolutePath}."));
        var signInFields = signInForm.FieldsWithCredentials(email, password);
        page = await Step("post the sign-in form", () => FollowAsync(browser, signInForm.Action, signInFields));

        if (HtmlForm.FindAll(page.Html, page.Uri).Any(form => form.HasPassword)) {
            throw Fail("post the sign-in form", $"the server showed a sign-in form again at {page.Uri.AbsolutePath}");
        }

        // 3. The authorization form, unless the server went straight to the code.
        var code = FindCode(page);

        if (code is null) {
            var authorizeForm = Step("find the authorization form", () => FindAuthorizeForm(page));
            page = await Step(
                "post the authorization form",
                () => FollowAsync(browser, authorizeForm.Action, authorizeForm.SubmitFields()));
            code = FindCode(page);
        }

        if (code is null) {
            throw Fail("read the out-of-band code", $"no code at {page.Uri.AbsolutePath}");
        }

        // 4. The library's own code exchange.
        var token = await Step(
            "exchange the code", () => authorization.ExchangeCodeAsync(app, request, code));

        return token.AccessToken;
    }

    private static HtmlForm FindAuthorizeForm(LivePage page) {
        var forms = HtmlForm.FindAll(page.Html, page.Uri);

        // Mastodon's deny button is a second form to the same address, with _method=delete.
        return forms.FirstOrDefault(form =>
                form.Action.AbsolutePath.Contains("/oauth/authorize", StringComparison.Ordinal) && !form.IsDelete)
            ?? forms.FirstOrDefault(form => !form.IsDelete && form.Method == "POST")
            ?? throw new InvalidOperationException(
                $"No authorization form at {page.Uri.AbsolutePath} (HTTP {(int)page.Status}).");
    }

    private static string? FindCode(LivePage page) {
        // A redirect address with ?code=…, or the code the out-of-band page shows.
        foreach (var uri in page.Visited) {
            var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);

            foreach (var pair in query) {
                if (pair.StartsWith("code=", StringComparison.Ordinal)) {
                    return MastodonAuthorization.ParseCode(uri.ToString());
                }
            }
        }

        var match = CodeInPage().Match(page.Html);

        return match.Success ? WebUtility.HtmlDecode(match.Groups["code"].Value).Trim() : null;
    }

    private static async Task<LivePage> FollowAsync(
        HttpClient browser, Uri uri, IReadOnlyList<KeyValuePair<string, string>>? form) {
        List<Uri> visited = [];
        using var first = form is null
            ? new HttpRequestMessage(HttpMethod.Get, uri)
            : new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(form) };
        var response = await browser.SendAsync(first);

        for (var redirects = 0; ; redirects++) {
            visited.Add(uri);
            var status = response.StatusCode;

            if ((int)status is >= 300 and < 400 && response.Headers.Location is { } location) {
                response.Dispose();

                if (redirects == MaxRedirects) {
                    throw new InvalidOperationException($"More than {MaxRedirects} redirects from {uri.AbsolutePath}.");
                }

                uri = location.IsAbsoluteUri ? location : new Uri(uri, location);

                if (uri.Scheme is not ("http" or "https")) {
                    // The out-of-band redirect itself (urn:ietf:wg:oauth:2.0:oob?code=…).
                    visited.Add(uri);

                    return new LivePage(uri, status, string.Empty, visited);
                }

                response = await browser.GetAsync(uri);

                continue;
            }

            using (response) {
                var html = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) {
                    throw new InvalidOperationException($"HTTP {(int)status} from {uri.AbsolutePath}.");
                }

                return new LivePage(uri, status, html, visited);
            }
        }
    }

    private static T Step<T>(string step, Func<T> action) {
        try {
            return action();
        } catch (Exception exception) when (exception is not InvalidOperationException { Source: "LiveSignIn" }) {
            throw Fail(step, exception.Message, exception);
        }
    }

    private static async Task<T> Step<T>(string step, Func<Task<T>> action) {
        try {
            return await action();
        } catch (Exception exception) when (exception is not InvalidOperationException { Source: "LiveSignIn" }) {
            throw Fail(step, exception.Message, exception);
        }
    }

    private static InvalidOperationException Fail(string step, string message, Exception? inner = null) =>
        new($"Live sign-in failed at the step \"{step}\": {message}", inner) { Source = "LiveSignIn" };

    // GoToSocial's out-of-band page shows the code in a <code> element; Mastodon's in an input.
    [GeneratedRegex(
        """<code[^>]*>(?<code>[A-Za-z0-9_\-]{16,})</code>|<input[^>]*\bvalue="(?<code>[A-Za-z0-9_\-]{16,})"[^>]*\breadonly""",
        RegexOptions.IgnoreCase)]
    private static partial Regex CodeInPage();
}
