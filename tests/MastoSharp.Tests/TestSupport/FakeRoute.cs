using System.Globalization;
using System.Net;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// What the <see cref="FakeHttpHandler"/> answers to one method and URI: a status, headers and a
/// body, after an optional delay; or a redirect, or an exception.
/// </summary>
public sealed class FakeRoute {
    private readonly List<KeyValuePair<string, string>> headers = [];

    internal FakeRoute(HttpMethod method, Uri uri) {
        Method = method;
        Uri = uri;
    }

    internal HttpMethod Method { get; }

    internal Uri Uri { get; }

    internal HttpStatusCode Status { get; private set; } = HttpStatusCode.OK;

    internal string? Body { get; private set; }

    internal TimeSpan Delay { get; private set; }

    internal Exception? Exception { get; private set; }

    internal Uri? RedirectTarget { get; private set; }

    internal IReadOnlyList<KeyValuePair<string, string>> Headers => headers;

    public FakeRoute WithStatus(HttpStatusCode status) {
        Status = status;

        return this;
    }

    public FakeRoute WithBody(string body) {
        Body = body;

        return this;
    }

    public FakeRoute WithFixture(string relativePath) => WithBody(Fixture.Read(relativePath));

    public FakeRoute WithHeader(string name, string value) {
        headers.Add(new(name, value));

        return this;
    }

    public FakeRoute WithRateLimit(int limit, int remaining, string reset) =>
        WithHeader("X-RateLimit-Limit", limit.ToString(CultureInfo.InvariantCulture))
            .WithHeader("X-RateLimit-Remaining", remaining.ToString(CultureInfo.InvariantCulture))
            .WithHeader("X-RateLimit-Reset", reset);

    public FakeRoute WithDelay(TimeSpan delay) {
        Delay = delay;

        return this;
    }

    public FakeRoute Throws(Exception exception) {
        Exception = exception;

        return this;
    }

    public FakeRoute RedirectsTo(string uri) {
        RedirectTarget = new Uri(uri);

        return this;
    }

    // A route with a query string matches that query exactly; one without matches any query.
    internal bool Matches(HttpMethod method, Uri uri) =>
        method == Method
        && (string.IsNullOrEmpty(Uri.Query)
            ? uri.GetLeftPart(UriPartial.Path) == Uri.GetLeftPart(UriPartial.Path)
            : uri.AbsoluteUri == Uri.AbsoluteUri);
}
