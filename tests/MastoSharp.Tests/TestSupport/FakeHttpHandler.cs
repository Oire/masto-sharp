using System.Net;
using System.Text;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// An <see cref="HttpMessageHandler"/> that answers from routes instead of the network, and
/// records every request. A request no route matches is answered 404, as a server answers a path
/// it does not have. A redirect is followed inside the handler, as <c>SocketsHttpHandler</c>
/// follows it, so the response's request URI is the final one.
/// </summary>
public sealed class FakeHttpHandler: HttpMessageHandler {
    private const int MaxRedirects = 10;

    private readonly Lock gate = new();
    private readonly List<FakeRoute> routes = [];
    private readonly List<RecordedRequest> requests = [];

    /// <summary>
    /// Gets or sets the clock each request's <see cref="RecordedRequest.ReceivedAt"/> is read from,
    /// for a test on a fake clock that checks when requests were sent.
    /// </summary>
    public TimeProvider? Clock { get; set; }

    /// <summary>Gets the requests received so far, in order.</summary>
    public IReadOnlyList<RecordedRequest> Requests {
        get {
            lock (gate) {
                return [.. requests];
            }
        }
    }

    /// <summary>Adds a route for a method and an absolute URI; a later route wins over an earlier one.</summary>
    public FakeRoute On(HttpMethod method, string uri) {
        var route = new FakeRoute(method, new Uri(uri));

        lock (gate) {
            routes.Insert(0, route);
        }

        return route;
    }

    /// <summary>Creates an <see cref="HttpClient"/> over this handler, with no timeout of its own.</summary>
    public HttpClient CreateClient() => new(this, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };

    /// <summary>
    /// Creates a <see cref="MastodonClient"/> for <c>https://social.example.com</c> over this handler.
    /// </summary>
    public MastodonClient CreateMastodonClient(string? accessToken = "token", MastodonClientOptions? options = null) =>
        new(new Uri("https://social.example.com"), accessToken,
            (options ?? new MastodonClientOptions()) with { HttpClient = CreateClient() });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken) {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        // The values as sent, each joined with its header's own separator (a space for User-Agent).
        var headers = request.Headers.NonValidated
            .Concat(request.Content?.Headers.NonValidated ?? [])
            .ToDictionary(header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        lock (gate) {
            requests.Add(new RecordedRequest(request.Method, request.RequestUri!, headers, body, Clock?.GetUtcNow()));
        }

        for (var redirects = 0; ; redirects++) {
            var route = FindRoute(request.Method, request.RequestUri!);

            if (route is null) {
                return Respond(request, HttpStatusCode.NotFound, """{"error":"Record not found"}""", []);
            }

            if (route.Delay > TimeSpan.Zero) {
                await Task.Delay(route.Delay, cancellationToken);
            }

            if (route.Exception is not null) {
                throw route.Exception;
            }

            if (route.RedirectTarget is null || redirects == MaxRedirects) {
                var (status, responseBody) = route.TakeResponse();
                var response = Respond(request, status, responseBody, route.Headers);

                if (route.BodyException is not null) {
                    response.Content = new StreamContent(new FailingStream(route.BodyException));
                }

                return response;
            }

            request.RequestUri = route.RedirectTarget;
        }
    }

    private FakeRoute? FindRoute(HttpMethod method, Uri uri) {
        lock (gate) {
            return routes.FirstOrDefault(route => route.Matches(method, uri));
        }
    }

    private static HttpResponseMessage Respond(
        HttpRequestMessage request, HttpStatusCode status, string? body,
        IEnumerable<KeyValuePair<string, string>> headers) {
        var response = new HttpResponseMessage(status) {
            RequestMessage = request,
            Content = new StringContent(body ?? string.Empty, Encoding.UTF8, "application/json"),
        };

        foreach (var (name, value) in headers) {
            if (!response.Headers.TryAddWithoutValidation(name, value)) {
                response.Content.Headers.TryAddWithoutValidation(name, value);
            }
        }

        return response;
    }
}
