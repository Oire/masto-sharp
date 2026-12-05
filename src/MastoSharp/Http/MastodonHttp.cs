using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Http;

/// <summary>
/// The request pipeline every API call goes through: it builds the URI, adds the headers (the
/// access token per request, never on the shared <see cref="HttpClient"/>), applies the timeout,
/// reads the rate-limit and <c>Link</c> headers, and maps every failure to its exception.
/// </summary>
/// <remarks>
/// Safe to use from several threads at once: its only mutable state is the latest rate-limit
/// status, read and written atomically.
/// </remarks>
internal sealed partial class MastodonHttp {
    private const int BodyExcerptLength = 512;
    private const string IdempotencyKeyHeader = "Idempotency-Key";

    private readonly Uri baseUri;
    private readonly string? accessToken;
    private readonly MastodonClientOptions options;
    private readonly HttpClient httpClient;
    private readonly ILogger logger;
    private RateLimitStatus? lastRateLimit;

    public MastodonHttp(Uri baseUri, string? accessToken, MastodonClientOptions options) {
        this.baseUri = baseUri;
        this.accessToken = accessToken;
        this.options = options;
        httpClient = options.HttpClient ?? DefaultHttpClient.Instance;
        logger = options.LoggerFactory?.CreateLogger<MastodonClient>() ?? NullLogger<MastodonClient>.Instance;
    }

    /// <summary>Gets the access token, for the streaming handshake; never logged.</summary>
    public string? AccessToken => accessToken;

    /// <summary>Gets the latest response's rate-limit status.</summary>
    public RateLimitStatus? LastRateLimit => Volatile.Read(ref lastRateLimit);

    /// <summary>Builds the absolute URI of a path (with its leading slash) and a query.</summary>
    public Uri BuildUri(string path, QueryBuilder? query = null) {
        var queryString = query?.ToString();

        return new Uri(baseUri, string.IsNullOrEmpty(queryString) ? path : $"{path}?{queryString}");
    }

    /// <summary>Creates a JSON body through <see cref="MastodonJsonContext"/>'s type information.</summary>
    public static HttpContent CreateJsonContent<TBody>(TBody body, JsonTypeInfo<TBody> bodyType) =>
        JsonContent.Create(body, bodyType);

    /// <summary>Sends a GET and reads the response as <typeparamref name="T"/>.</summary>
    public Task<T> GetAsync<T>(string path, QueryBuilder? query, JsonTypeInfo<T> responseType,
        CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, path, query, content: null, responseType, cancellationToken);

    /// <summary>
    /// Sends a GET for one page of a list, with the paging added after the rest of the query, and
    /// reads its <c>Link</c> header into the paging of the pages beside it.
    /// </summary>
    public Task<Page<T>> GetPageAsync<T>(string path, QueryBuilder? query, Paging? paging,
        JsonTypeInfo<IReadOnlyList<T>> responseType, CancellationToken cancellationToken) {
        if (paging is not null) {
            query ??= new QueryBuilder();
            paging.AddTo(query);
        }

        return SendCoreAsync(
            HttpMethod.Get, BuildUri(path, query), content: null, options.RequestTimeout,
            (response, body) => {
                var items = ParseBody(response, body, responseType);
                var (next, previous) = LinkHeader.Read(response);

                return new Page<T>(items, next, previous);
            },
            cancellationToken);
    }

    /// <summary>
    /// Sends a GET for a paged response that is not a plain list (grouped notifications), and
    /// reads its <c>Link</c> header into the paging of the pages beside it.
    /// </summary>
    public Task<(T Value, Paging? Next, Paging? Previous)> GetWithPagingAsync<T>(
        string path, QueryBuilder? query, JsonTypeInfo<T> responseType, CancellationToken cancellationToken) =>
        SendCoreAsync(
            HttpMethod.Get, BuildUri(path, query), content: null, options.RequestTimeout,
            (response, body) => {
                var value = ParseBody(response, body, responseType);
                var (next, previous) = LinkHeader.Read(response);

                return (value, next, previous);
            },
            cancellationToken);

    /// <summary>
    /// Sends a request with an optional body (JSON, form or multipart) and reads the response as
    /// <typeparamref name="T"/>, within <c>timeout</c>, or <see cref="MastodonClientOptions.RequestTimeout"/>
    /// when it is null. With <c>bodyHoldsSecrets</c> (a token or an app registration, which carry
    /// an access token or a client secret), a response that cannot be read keeps no excerpt of its body.
    /// </summary>
    public Task<T> SendAsync<T>(HttpMethod method, string path, QueryBuilder? query, HttpContent? content,
        JsonTypeInfo<T> responseType, CancellationToken cancellationToken, TimeSpan? timeout = null,
        bool bodyHoldsSecrets = false) =>
        SendCoreAsync(
            method, BuildUri(path, query), content, timeout ?? options.RequestTimeout,
            (response, body) => ParseBody(response, body, responseType, keepExcerpt: !bodyHoldsSecrets),
            cancellationToken);

    /// <summary>
    /// Sends a request with a JSON body and reads the response as <typeparamref name="T"/>, with an
    /// <c>Idempotency-Key</c> header when <c>idempotencyKey</c> is given (<see cref="IdempotencyKeyOrNew"/>).
    /// With <c>bodyHoldsSecrets</c> (a new account's token), a response that cannot be read keeps
    /// no excerpt of its body.
    /// </summary>
    public Task<T> SendJsonAsync<TBody, T>(HttpMethod method, string path, TBody body, JsonTypeInfo<TBody> bodyType,
        JsonTypeInfo<T> responseType, CancellationToken cancellationToken, string? idempotencyKey = null,
        bool bodyHoldsSecrets = false) =>
        SendCoreAsync(
            method, BuildUri(path), CreateJsonContent(body, bodyType), options.RequestTimeout,
            (response, responseBody) => ParseBody(response, responseBody, responseType, keepExcerpt: !bodyHoldsSecrets),
            cancellationToken, idempotencyKey: idempotencyKey);

    /// <summary>
    /// The <c>Idempotency-Key</c> to send: the caller's, or a new GUID when it gave none, so that
    /// every post and chat message sends one, in one format.
    /// </summary>
    public static string IdempotencyKeyOrNew(string? given) =>
        string.IsNullOrEmpty(given) ? Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture) : given;

    /// <summary>
    /// Sends a request with an optional body and reads the response as <typeparamref name="T"/>,
    /// then lets <paramref name="read"/> combine it with the response (its status code, which
    /// tells a media upload still being processed from a finished one), within <c>timeout</c>, or
    /// <see cref="MastodonClientOptions.RequestTimeout"/> when it is null.
    /// </summary>
    public Task<TResult> SendWithResponseAsync<T, TResult>(HttpMethod method, string path, HttpContent? content,
        JsonTypeInfo<T> responseType, Func<T, HttpResponseMessage, TResult> read, CancellationToken cancellationToken,
        TimeSpan? timeout = null) =>
        SendCoreAsync(
            method, BuildUri(path), content, timeout ?? options.RequestTimeout,
            (response, body) => read(ParseBody(response, body, responseType), response),
            cancellationToken);

    /// <summary>
    /// Sends a GET and reads the response as <typeparamref name="T"/>, then lets
    /// <paramref name="read"/> combine it with the response's headers.
    /// </summary>
    public Task<TResult> GetWithHeadersAsync<T, TResult>(string path, QueryBuilder? query, JsonTypeInfo<T> responseType,
        Func<T, HttpResponseMessage, TResult> read, CancellationToken cancellationToken) =>
        SendCoreAsync(
            HttpMethod.Get, BuildUri(path, query), content: null, options.RequestTimeout,
            (response, body) => read(ParseBody(response, body, responseType), response),
            cancellationToken);

    /// <summary>
    /// Sends a GET to an absolute URI, which may be on another host (server detection), and reads
    /// the response as <typeparamref name="T"/>, with the final URI after any redirect.
    /// </summary>
    public Task<(T Value, Uri FinalUri)> GetWithFinalUriAsync<T>(Uri uri, JsonTypeInfo<T> responseType,
        CancellationToken cancellationToken) =>
        SendCoreAsync(
            HttpMethod.Get, uri, content: null, options.RequestTimeout,
            (response, body) => (ParseBody(response, body, responseType), FinalUri(response, uri)),
            cancellationToken);

    /// <summary>
    /// Sends a GET to an absolute URI with the given <c>Accept</c> header and reads the response as
    /// text (host-meta, which is XML), with the final URI after any redirect.
    /// </summary>
    public Task<(string Text, Uri FinalUri)> GetTextAsync(
        Uri uri, string accept, CancellationToken cancellationToken) =>
        SendCoreAsync(
            HttpMethod.Get, uri, content: null, options.RequestTimeout,
            (response, body) => (Encoding.UTF8.GetString(body), FinalUri(response, uri)),
            cancellationToken, accept);

    /// <summary>Sends a request whose response body, if any, the caller does not need.</summary>
    public Task SendAsync(HttpMethod method, string path, QueryBuilder? query, HttpContent? content,
        CancellationToken cancellationToken) =>
        SendCoreAsync(
            method, BuildUri(path, query), content, options.RequestTimeout, (_, _) => true, cancellationToken);

    /// <summary>
    /// Sends a request without a body whose response body, if any, the caller does not need, and
    /// returns the success status the server answered with (an annual report's 200 or 202).
    /// </summary>
    public Task<HttpStatusCode> SendForStatusAsync(HttpMethod method, string path,
        CancellationToken cancellationToken) =>
        SendCoreAsync(
            method, BuildUri(path), content: null, options.RequestTimeout, (response, _) => response.StatusCode,
            cancellationToken);

    private async Task<TResult> SendCoreAsync<TResult>(
        HttpMethod method, Uri uri, HttpContent? content, TimeSpan timeout,
        Func<HttpResponseMessage, byte[], TResult> readResponse, CancellationToken cancellationToken,
        string accept = "application/json", string? idempotencyKey = null) {
        cancellationToken.ThrowIfCancellationRequested();

        // The path alone, never the query, goes into logs and exception messages.
        var path = uri.AbsolutePath;

        using var timeoutSource = new CancellationTokenSource(timeout, options.TimeProvider);
        using var linkedSource =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        using var request = CreateRequest(method, uri, content, accept, idempotencyKey);

        LogSending(method.Method, path);

        try {
            using var response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linkedSource.Token)
                .ConfigureAwait(false);

            var rateLimit = RateLimitHeaders.Read(response);

            if (rateLimit is not null) {
                Volatile.Write(ref lastRateLimit, rateLimit);
            }

            byte[] body;

            try {
                body = await response.Content.ReadAsByteArrayAsync(linkedSource.Token).ConfigureAwait(false);
            } catch (Exception exception) when (exception is HttpRequestException or IOException) {
                // HttpContent reports a body cut off midway as an HttpRequestException ("Error while
                // copying content to a stream"), which would read as a failure to connect.
                LogFailed(method.Method, path, exception);
                throw new MastodonConnectionException(
                    $"{method.Method} {path} failed while reading the response: {exception.Message}", exception);
            }

            LogReceived(method.Method, path, (int)response.StatusCode);

            if (!response.IsSuccessStatusCode) {
                throw CreateApiException(response, body, rateLimit);
            }

            return readResponse(response, body);
        } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            // Only a cancellation the caller asked for stays a cancellation, with the caller's token.
            cancellationToken.ThrowIfCancellationRequested();
            throw;
        } catch (OperationCanceledException exception) when (timeoutSource.IsCancellationRequested) {
            LogFailed(method.Method, path, exception);
            throw new MastodonConnectionException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{method.Method} {path} did not complete within {timeout.TotalSeconds:0.###} seconds."),
                exception);
        } catch (OperationCanceledException exception) {
            // Neither the caller nor the library's timeout: an HttpClient's own Timeout.
            LogFailed(method.Method, path, exception);
            throw new MastodonConnectionException(
                $"{method.Method} {path} was canceled by the HttpClient, most likely by its own Timeout.", exception);
        } catch (HttpRequestException exception) {
            LogFailed(method.Method, path, exception);
            throw new MastodonConnectionException($"{method.Method} {path} failed: {exception.Message}", exception);
        } catch (IOException exception) {
            LogFailed(method.Method, path, exception);
            throw new MastodonConnectionException(
                $"{method.Method} {path} failed while reading the response: {exception.Message}", exception);
        }
    }

    private HttpRequestMessage CreateRequest(
        HttpMethod method, Uri uri, HttpContent? content, string accept, string? idempotencyKey) {
        var request = new HttpRequestMessage(method, uri) { Content = content };

        request.Headers.TryAddWithoutValidation("Accept", accept);
        request.Headers.TryAddWithoutValidation("User-Agent", options.UserAgent);

        if (idempotencyKey is not null) {
            request.Headers.TryAddWithoutValidation(IdempotencyKeyHeader, idempotencyKey);
        }

        if (accessToken is not null) {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return request;
    }

    // The handler sets the request's URI to the last one it was redirected to.
    private static Uri FinalUri(HttpResponseMessage response, Uri requested) =>
        response.RequestMessage?.RequestUri is { IsAbsoluteUri: true } final ? final : requested;

    private MastodonApiException CreateApiException(
        HttpResponseMessage response, byte[] body, RateLimitStatus? rateLimit) {
        var errorResponse = TryParseError(body);
        var error = errorResponse?.Error;
        var description = errorResponse?.ErrorDescription;
        var statusCode = response.StatusCode;

        return (int)statusCode switch {
            400 => new MastodonBadRequestException(error, description, rateLimit),
            401 => new MastodonUnauthorizedException(error, description, rateLimit),
            403 => new MastodonForbiddenException(error, description, rateLimit),
            404 or 410 => new MastodonNotFoundException(statusCode, error, description, rateLimit),
            409 => new MastodonConflictException(error, description, rateLimit),
            422 => new MastodonValidationException(error, description, ToDetails(errorResponse?.Details), rateLimit),
            429 => new MastodonRateLimitException(
                error, description, rateLimit,
                RateLimitHeaders.ReadRetryAfter(response, rateLimit, options.TimeProvider)),
            >= 500 and <= 599 => new MastodonServerException(statusCode, error, description, rateLimit),
            _ => new MastodonApiException(statusCode, error, description, rateLimit),
        };
    }

    // An error body that is not the expected JSON (a proxy's HTML page) still maps by its status.
    // Mastodon's collection methods nest the error object in "error" on a 422
    // ({"error": {"error": …, "details": …}}); that inner object is read as the error.
    private static ErrorResponse? TryParseError(byte[] body) {
        if (body.Length == 0) {
            return null;
        }

        try {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var error = root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("error", out var nested) && nested.ValueKind == JsonValueKind.Object
                    ? nested
                    : root;

            return error.Deserialize(InternalJsonContext.Default.ErrorResponse);
        } catch (JsonException) {
            return null;
        }
    }

    private static Dictionary<string, IReadOnlyList<ValidationErrorDetail>>? ToDetails(
        Dictionary<string, ValidationErrorDetail[]>? details) =>
        details?.ToDictionary(
            field => field.Key,
            IReadOnlyList<ValidationErrorDetail> (field) => field.Value ?? [],
            StringComparer.Ordinal);

    private static T ParseBody<T>(
        HttpResponseMessage response, byte[] body, JsonTypeInfo<T> responseType, bool keepExcerpt = true) {
        var request = $"{response.RequestMessage?.Method.Method} {response.RequestMessage?.RequestUri?.AbsolutePath}";
        var excerpt = keepExcerpt ? Excerpt(body) : string.Empty;

        try {
            return JsonSerializer.Deserialize(body, responseType)
                ?? throw new MastodonResponseException(
                    $"The response to {request} was null where {typeof(T).Name} was expected.",
                    response.StatusCode, excerpt, innerException: null);
        } catch (JsonException exception) {
            throw new MastodonResponseException(
                $"The response to {request} is not the JSON expected for {typeof(T).Name}: {exception.Message}",
                response.StatusCode, excerpt, exception);
        }
    }

    private static string Excerpt(byte[] body) {
        // Four bytes are enough for any one character, so this many bytes hold the excerpt.
        var text = Encoding.UTF8.GetString(body, 0, Math.Min(body.Length, BodyExcerptLength * 4));

        return text.Length <= BodyExcerptLength ? text : text[..BodyExcerptLength];
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Sending {Method} {Path}")]
    private partial void LogSending(string method, string path);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Method} {Path} answered {StatusCode}")]
    private partial void LogReceived(string method, string path, int statusCode);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Method} {Path} failed")]
    private partial void LogFailed(string method, string path, Exception exception);
}
