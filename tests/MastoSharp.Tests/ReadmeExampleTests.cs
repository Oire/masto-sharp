using System.Net;
using System.Text;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests;

/// <summary>
/// Runs the examples of README.md's <em>Usage</em> section against <see cref="FakeHttpHandler"/>.
/// </summary>
/// <remarks>
/// README examples are the first thing anyone runs and the first thing to rot, because nothing
/// compiles them. Each test is its section's example copied by hand, with only the network
/// swapped for the fake handler (the options passed to the constructors, a memory stream for the
/// file, the in-memory transport for the socket), and asserts the values the README shows beside
/// it. A change that breaks an example fails here, and the README is updated with the test.
/// </remarks>
public class ReadmeExampleTests {
    private const string ApiBase = "https://social.example.com";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task DetectingTheServer_Section() {
        var server = await DetectAsync();

        server.Software.ToString().Should().Be("mastodon");
        server.Version!.ToString().Should().Be("5.0.0");
        server.ApiBaseUri.ToString().Should().Be("https://social.example.com/");
        server.AccountDomain.Should().Be("example.com");

        var grouped = ServerFeatures.Get(server, ServerFeature.GroupedNotifications);
        var quotes = ServerFeatures.IsSupported(server, ServerFeature.QuotesWrite);

        grouped.Should().Be(FeatureSupport.Supported);
        quotes.Should().BeTrue();
    }

    [Fact]
    public async Task SigningIn_WithTheLoopbackListener() {
        var server = await DetectAsync();
        AddSignInRoutes();

        var authorization = new MastodonAuthorization(handler.CreateOptions());
        var scopes = new OAuthScopes(OAuthScopes.Read, OAuthScopes.Write);

        await using var listener = new LoopbackRedirectListener();
        listener.Start();

        var app = await authorization.RegisterAppAsync(server.ApiBaseUri, new AppRegistrationParameters {
            ClientName = "A desktop client",
            RedirectUris = [listener.RedirectUri],
            Scopes = scopes,
        });
        var metadata = await authorization.GetServerMetadataAsync(server.ApiBaseUri);
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            server.ApiBaseUri, app, listener.RedirectUri, scopes, metadata);

        // Open request.Url in the user's browser; the listener waits for the redirect.
        var wait = listener.WaitForCodeAsync(request.State);
        await BrowserReturnsAsync(listener.RedirectUri, $"code=code-from-the-server&state={request.State}");
        var code = await wait.WaitAsync(TimeSpan.FromSeconds(10));
        var token = await authorization.ExchangeCodeAsync(app, request, code);

        code.Should().Be("code-from-the-server");
        token.AccessToken.Should().Be("access-token-Qp93sD");
        request.CodeVerifier.Should().NotBeNull("the server's metadata allows PKCE");
        handler.Requests[^1].Body.Should().Contain("code=code-from-the-server")
            .And.Contain("code_verifier=");
        token.ToString().Should().NotContain(token.AccessToken);
    }

    [Fact]
    public async Task SigningIn_WithAnOutOfBandCode() {
        var server = await DetectAsync();
        AddSignInRoutes();
        var authorization = new MastodonAuthorization(handler.CreateOptions());
        var scopes = new OAuthScopes(OAuthScopes.Read, OAuthScopes.Write);
        var metadata = await authorization.GetServerMetadataAsync(server.ApiBaseUri);

        var app = await authorization.RegisterAppAsync(server.ApiBaseUri, new AppRegistrationParameters {
            ClientName = "A desktop client",
            RedirectUris = [AuthorizationRequest.OutOfBandRedirectUri],
            Scopes = scopes,
        });
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            server.ApiBaseUri, app, AuthorizationRequest.OutOfBandRedirectUri, scopes, metadata);

        // Show request.Url, then ask the user for what the server showed them.
        foreach (var pasted in new[] { "code-from-the-server", "http://127.0.0.1/?code=code-from-the-server" }) {
            var code = MastodonAuthorization.ParseCode(pasted);
            var token = await authorization.ExchangeCodeAsync(app, request, code);

            code.Should().Be("code-from-the-server");
            token.AccessToken.Should().Be("access-token-Qp93sD");
        }

        handler.Requests[^1].Body.Should().Contain("redirect_uri=urn%3Aietf%3Awg%3Aoauth%3A2.0%3Aoob");
    }

    [Fact]
    public async Task SigningUp_AndSigningOut() {
        var server = await DetectAsync();
        AddSignInRoutes();
        handler.On(HttpMethod.Post, ApiBase + "/oauth/revoke").WithBody("{}");
        var authorization = new MastodonAuthorization(handler.CreateOptions());
        var scopes = new OAuthScopes(OAuthScopes.Read, OAuthScopes.Write);
        await using var listener = new LoopbackRedirectListener();
        listener.Start();
        var app = await authorization.RegisterAppAsync(server.ApiBaseUri, new AppRegistrationParameters {
            ClientName = "A desktop client",
            RedirectUris = [listener.RedirectUri],
            Scopes = scopes,
        });
        var metadata = await authorization.GetServerMetadataAsync(server.ApiBaseUri);
        const string inviteCode = "Xy7Bq2Lm";

        var signUp = MastodonAuthorization.CreateAuthorizationRequest(
            server.ApiBaseUri, app, listener.RedirectUri, scopes, metadata,
            new AuthorizationParameters { Prompt = OAuthPrompt.Create, InviteCode = inviteCode });

        var wait = listener.WaitForCodeAsync(signUp.State);
        await BrowserReturnsAsync(listener.RedirectUri, $"code=code-from-the-server&state={signUp.State}");
        var code = await wait.WaitAsync(TimeSpan.FromSeconds(10));
        var token = await authorization.ExchangeCodeAsync(app, signUp, code);

        // Later, to sign out:
        await authorization.RevokeTokenAsync(server.ApiBaseUri, app, token.AccessToken);

        signUp.Url.Query.Should().Contain("prompt=create").And.Contain("invite_code=Xy7Bq2Lm");
        var revoke = handler.Requests[^1];
        revoke.Method.Should().Be(HttpMethod.Post);
        revoke.Uri.AbsoluteUri.Should().Be(ApiBase + "/oauth/revoke");
        revoke.Body.Should().Contain("token=access-token-Qp93sD");
    }

    [Fact]
    public async Task ReadingATimelineAndAThread_Section() {
        var server = await DetectAsync();
        handler.On(HttpMethod.Get, ApiBase + "/api/v1/timelines/home?limit=20")
            .WithFixture("mastodon/timeline-home.json")
            .WithHeader("Link", $"<{ApiBase}/api/v1/timelines/home?max_id=113597841203456789>; rel=\"next\"");
        handler.On(HttpMethod.Get, ApiBase + "/api/v1/timelines/home?max_id=113597841203456789")
            .WithBody("[]");
        handler.On(HttpMethod.Get, ApiBase + "/api/v1/statuses/113598100000000001/context")
            .WithFixture("mastodon/context.json");
        var token = new OAuthToken { AccessToken = "access-token-Qp93sD" };
        var lines = new List<string>();

        var client = new MastodonClient(
            server.ApiBaseUri, token.AccessToken,
            new MastodonClientOptions { Server = server, HttpClient = handler.CreateClient() });

        var page = await client.Timelines.GetHomeAsync(paging: Paging.Latest(20));

        foreach (var status in page.Items) {
            lines.Add($"{status.Account.Acct}: {status.Content}");
        }

        Page<Status>? older = null;

        if (page.Next is { } next) {
            older = await client.Timelines.GetHomeAsync(paging: next);
        }

        lines.Should().HaveCount(2);
        lines[1].Should().Be("alice: <p>Green tea or black? Asking for a train journey.</p>");
        page.Items[0].Reblog.Should().NotBeNull("the first post is a boost");
        older.Should().NotBeNull();
        older!.Items.Should().BeEmpty();

        var context = await client.Statuses.GetContextAsync("113598100000000001");

        context.Ancestors.Should().HaveCount(1);
        context.Descendants.Should().HaveCount(2);
        handler.Requests.Should().OnlyContain(request => request.Header("Authorization") == null
            || request.Header("Authorization") == "Bearer access-token-Qp93sD");
    }

    [Fact]
    public async Task AnotherServersTimeline_Section() {
        handler.On(HttpMethod.Get, "https://other.example.org/api/v1/timelines/public")
            .WithFixture("mastodon/timeline-public.json");

        var other = new MastodonClient(
            new Uri("https://other.example.org"), accessToken: null,
            new MastodonClientOptions { HttpClient = handler.CreateClient() });
        var local = await other.Timelines.GetPublicAsync(new PublicTimelineParameters { Local = true });

        local.Items.Count.Should().Be(2);
        var request = handler.Requests.Single();
        request.Uri.Query.Should().Be("?local=true");
        request.Header("Authorization").Should().BeNull();
    }

    [Fact]
    public async Task Posting_WithAnIdempotencyKey() {
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/statuses").WithFixture("mastodon/status-posted.json");
        var client = CreateClient();

        var posted = await client.Statuses.PostAsync(new PostStatusParameters {
            Text = "The night train was forty minutes late again.",
            Visibility = StatusVisibility.Unlisted,
            IdempotencyKey = "draft-42",
        });

        posted.Id.Should().Be("113598100000000001");
        var request = handler.Requests.Single();
        request.Header("Idempotency-Key").Should().Be("draft-42");
        request.Body.Should().Contain("\"status\":\"The night train was forty minutes late again.\"")
            .And.Contain("\"visibility\":\"unlisted\"");
    }

    [Fact]
    public async Task Posting_WithMedia() {
        handler.On(HttpMethod.Post, ApiBase + "/api/v2/media").WithFixture("mastodon/media-processed.json");
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/statuses").WithFixture("mastodon/status-posted.json");
        var client = CreateClient();

        // The README opens harbor.jpg; the bytes do not matter here.
        await using var file = new MemoryStream(Encoding.UTF8.GetBytes("the image's bytes"));

        var media = await client.Media.UploadAsync(new MediaUpload {
            Content = file,
            FileName = "harbor.jpg",
            ContentType = "image/jpeg",
            Description = "Fishing boats moored in a small harbor at dawn, with mist over the water.",
        });

        await client.Statuses.PostAsync(new PostStatusParameters {
            Text = "Morning at the harbor.",
            MediaIds = [media.Id],
        });

        media.Id.Should().Be("113598200000000001");
        handler.Requests.Select(request => request.Uri.AbsolutePath).Should().Equal("/api/v2/media", "/api/v1/statuses");
        handler.Requests[1].Body.Should().Contain("\"media_ids\":[\"113598200000000001\"]");
    }

    [Fact]
    public async Task PostFormats_Section() {
        handler.WithNodeInfo("social.example.com", "gotosocial/nodeinfo-links.json", "gotosocial/nodeinfo.json", "2.1")
            .WithInstanceV2("social.example.com", "gotosocial/instance-v2.json");
        var server = await new ServerDetector(handler.CreateOptions()).DetectAsync("social.example.com");
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/statuses").WithFixture("mastodon/status-posted.json");
        var client = new MastodonClient(
            server.ApiBaseUri, "access-token-Qp93sD",
            new MastodonClientOptions { Server = server, HttpClient = handler.CreateClient() });

        if (server.PostFormats.Contains(StatusContentType.Markdown)) {
            await client.Statuses.PostAsync(new PostStatusParameters {
                Text = "The night train was *forty minutes* late again.",
                ContentType = StatusContentType.Markdown,
            });
        }

        server.Software.Should().Be(ServerSoftware.GoToSocial);
        handler.Requests[^1].Uri.AbsolutePath.Should().Be("/api/v1/statuses");
        handler.Requests[^1].Body.Should().Contain("\"content_type\":\"text/markdown\"");
    }

    [Fact]
    public async Task Streaming_FillsTheGap_AfterAReconnect() {
        var server = await DetectAsync();
        // The gap fill after the reconnect (any query but the first page's) answers two posts
        // newer than the streamed one, newest first, as Mastodon sends them.
        handler.On(HttpMethod.Get, ApiBase + "/api/v1/timelines/home")
            .WithBody($"[{MissedPost("113598400000000002")},{MissedPost("113598400000000001")}]");
        handler.On(HttpMethod.Get, ApiBase + "/api/v1/timelines/home?limit=20")
            .WithFixture("mastodon/timeline-home.json");
        var client = new MastodonClient(
            server.ApiBaseUri, "access-token-Qp93sD",
            new MastodonClientOptions { Server = server, HttpClient = handler.CreateClient() });
        var page = await client.Timelines.GetHomeAsync(paging: Paging.Latest(20));
        var transport = new InMemoryStreamingTransport();
        transport.Enqueue(new StatusEvent(new Status { Id = "113598300000000001" }, ["user"]));
        transport.Enqueue(new DeleteEvent("113597841203456789", ["user"]));
        transport.Disconnect(new IOException("The connection was reset."));
        var shown = new List<string>();
        var removed = new List<string>();
        var offline = new List<TimeSpan>();
        GapFill<Status>? lastMissed = null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var cancellationToken = timeout.Token;

        var newestId = page.Items[0].Id; // the newest post the home view shows

        await using var connection = await client.Streaming.ConnectAsync(
            new StreamingOptions { Instance = server.Instance, Transport = transport });
        await connection.SubscribeAsync(StreamName.User);

        await foreach (var streamEvent in connection.ReadEventsAsync(cancellationToken)) {
            switch (streamEvent) {
                case StatusEvent { Status: var status }:
                    shown.Add(status.Id);
                    newestId = status.Id;
                    break;
                case DeleteEvent { StatusId: var deletedId }:
                    removed.Add(deletedId);
                    break;
                case NotificationEvent:
                    break;
                case DisconnectedEvent { RetryIn: var retryIn }:
                    offline.Add(retryIn);
                    break;
                case ConnectedEvent { IsReconnect: true } or EventsDroppedEvent:
                    var missed = await Pagination.FetchNewerAsync(
                        (paging, token) => client.Timelines.GetHomeAsync(paging: paging, cancellationToken: token),
                        newestId, maxItems: 200, cancellationToken);

                    foreach (var status in missed.Items) {
                        shown.Add(status.Id);
                    }

                    if (missed.Items.Count > 0) {
                        newestId = missed.Items[^1].Id;
                    }

                    lastMissed = missed;
                    break;
            }

            if (lastMissed is not null) {
                break;
            }
        }

        page.Items[0].Id.Should().Be("113597900000000001");
        connection.Mode.Should().Be(MultiplexMode.Multiplexed);
        offline.Should().ContainSingle();
        removed.Should().Equal("113597841203456789");
        // The streamed post, then the missed ones oldest first.
        shown.Should().Equal("113598300000000001", "113598400000000001", "113598400000000002");
        lastMissed!.Complete.Should().BeTrue();
        newestId.Should().Be("113598400000000002");
        handler.Requests[^1].Uri.Query.Should().Contain("min_id=113598300000000001");
        // The subscription is sent again on the new socket. Whether the first one reached the first
        // socket depends on whether the queued disconnect closed it before SubscribeAsync sent: a
        // send on a closed socket is dropped, since the reconnect sends every subscription anyway.
        transport.SentMessages.Should().HaveCountGreaterThanOrEqualTo(1)
            .And.OnlyContain(message => message == """{"type":"subscribe","stream":"user"}""");
        transport.Connections.Should().HaveCount(2);
    }

    [Fact]
    public async Task WebPush_Section() {
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/push/subscription").WithFixture("mastodon/push-subscription.json");
        var client = CreateClient();
        var endpoint = new Uri("https://push.example.com/send/alice-phone");

        var keys = WebPushKeys.Create();

        var subscription = await client.Push.SubscribeAsync(new PushSubscriptionParameters {
            Endpoint = endpoint,
            P256dh = keys.PublicKey,
            Auth = keys.AuthSecret,
            Standard = true,
            Alerts = new PushAlerts { Mention = true, Follow = true },
        });

        subscription.Alerts.Mention.ToString().Should().Be("True");
        var body = handler.Requests.Single().Body;
        body.Should().Contain(keys.PublicKey).And.Contain("\"standard\":true");
        WebPushKeys.Import(keys.Export()).PublicKey.Should().Be(keys.PublicKey);
    }

    [Fact]
    public async Task TheAdminApi_Section() {
        handler.On(HttpMethod.Get, ApiBase + "/api/v2/admin/accounts").WithFixture("mastodon/admin-accounts.json");
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/admin/accounts/113600011122233344/approve")
            .WithFixture("mastodon/admin-account.json");
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/admin/accounts/109302436954722020/approve")
            .WithFixture("mastodon/admin-account.json");
        var client = CreateClient();

        var pending = await client.Admin.Accounts.GetAsync(
            new AdminAccountParameters { Status = AdminAccountStatus.Pending });

        foreach (var account in pending.Items) {
            await client.Admin.Accounts.ApproveAsync(account.Id);
        }

        handler.Requests[0].Uri.Query.Should().Contain("status=pending");
        handler.Requests.Skip(1).Select(request => request.Uri.AbsolutePath).Should().Equal(
            "/api/v1/admin/accounts/113600011122233344/approve",
            "/api/v1/admin/accounts/109302436954722020/approve");
    }

    [Fact]
    public async Task Errors_Section() {
        var client = CreateClient();
        var text = new string('a', 501);
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/statuses")
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-422-status.json");

        var validation = await client.Statuses
            .Invoking(statuses => statuses.PostAsync(new PostStatusParameters { Text = text }))
            .Should().ThrowAsync<MastodonValidationException>();

        validation.Which.Details["text"][0].Error.Should().Be("ERR_TOO_LONG");

        handler.On(HttpMethod.Post, ApiBase + "/api/v1/statuses")
            .WithStatus(HttpStatusCode.TooManyRequests)
            .WithFixture("mastodon/error.json")
            .WithHeader("Retry-After", "30")
            .WithRateLimit(300, 0, "2026-12-04T12:05:00.000Z");

        var rateLimited = await client.Statuses
            .Invoking(statuses => statuses.PostAsync(new PostStatusParameters { Text = "Hello" }))
            .Should().ThrowAsync<MastodonRateLimitException>();

        rateLimited.Which.RetryAfter.Should().Be(TimeSpan.FromSeconds(30));
        rateLimited.Which.IsTransient.Should().BeTrue();
    }

    [Fact]
    public async Task RateLimits_AreReadFromTheLatestResponse() {
        handler.On(HttpMethod.Get, ApiBase + "/api/v1/timelines/home")
            .WithBody("[]")
            .WithRateLimit(300, 299, "2026-12-04T12:05:00.000Z");
        var client = CreateClient();

        await client.Timelines.GetHomeAsync();

        client.LastRateLimit.Should().NotBeNull();

        if (client.LastRateLimit is { } rateLimit) {
            var line = $"{rateLimit.Remaining} of {rateLimit.Limit} left until {rateLimit.ResetsAt}";

            line.Should().StartWith("299 of 300 left until ");
            rateLimit.ResetsAt.Should().Be(new DateTimeOffset(2026, 12, 4, 12, 5, 0, TimeSpan.Zero));
        }
    }

    // The detection of "@alice@example.com": NodeInfo on the handle's domain names the API host.
    private async Task<ServerInfo> DetectAsync() {
        handler.WithNodeInfo("example.com", "mastodon/nodeinfo-links-split.json", "mastodon/nodeinfo.json")
            .WithInstanceV2("social.example.com", "mastodon/instance-v2.json");

        return await new ServerDetector(handler.CreateOptions()).DetectAsync("@alice@example.com");
    }

    private void AddSignInRoutes() {
        handler.On(HttpMethod.Post, ApiBase + "/api/v1/apps").WithFixture("mastodon/app.json");
        handler.On(HttpMethod.Get, ApiBase + "/.well-known/oauth-authorization-server")
            .WithFixture("mastodon/oauth-authorization-server.json");
        handler.On(HttpMethod.Post, "https://auth.example.com/oauth/token").WithFixture("mastodon/token.json");
    }

    private MastodonClient CreateClient() => handler.CreateMastodonClient("access-token-Qp93sD");

    // What the user's browser does after the server's authorization page: a GET of the redirect.
    private static async Task BrowserReturnsAsync(Uri redirectUri, string query) {
        using var browser = new HttpClient();
        using var response = await browser.GetAsync(new Uri($"{redirectUri.AbsoluteUri}?{query}"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // A post the stream missed: the status fixture under another ID.
    private static string MissedPost(string id) =>
        Fixture.Read("mastodon/status.json").Replace("113597841203456789", id, StringComparison.Ordinal);
}
