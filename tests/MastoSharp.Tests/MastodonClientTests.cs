using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests;

public class MastodonClientTests {
    private const string Token = "secret-token-4f9c2a";
    private const string DetailPath = "/api/v1/test";
    private const string DetailUri = "https://social.example.com/api/v1/test";
    private const string DetailBody = """{"error":"ERR_X","description":"a description"}""";

    private readonly FakeHttpHandler handler = new();

    [Theory]
    [InlineData("https://social.example.com", "https://social.example.com/")]
    [InlineData("https://social.example.com/some/path?query=1#fragment", "https://social.example.com/")]
    [InlineData("http://localhost:3000/", "http://localhost:3000/")]
    public void BaseUri_KeepsTheSchemeHostAndPort(string given, string expected) =>
        new MastodonClient(new Uri(given), Token).BaseUri.Should().Be(new Uri(expected));

    [Theory]
    [InlineData("ftp://social.example.com/")]
    [InlineData("/api/v1/timelines/home")]
    public void Constructor_RefusesAnAddressThatIsNotHttp(string given) {
        var act = () => new MastodonClient(new Uri(given, UriKind.RelativeOrAbsolute), Token);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(Token, true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void HasAccessToken_SaysWhetherThereIsOne(string? token, bool expected) =>
        new MastodonClient(new Uri("https://social.example.com"), token).HasAccessToken.Should().Be(expected);

    [Fact]
    public async Task EachRequest_CarriesTheBearerToken_AndTheSharedClientNeverDoes() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);

        await client.GetDetailAsync(DetailPath);
        await client.GetDetailAsync(DetailPath);

        handler.Requests.Should().HaveCount(2)
            .And.AllSatisfy(request => request.Header("Authorization").Should().Be($"Bearer {Token}"));
        httpClient.DefaultRequestHeaders.Authorization.Should().BeNull();
        httpClient.DefaultRequestHeaders.Should().BeEmpty();
    }

    [Fact]
    public async Task AnAnonymousClient_SendsNoAuthorizationHeader() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var client = new MastodonClient(
            new Uri("https://social.example.com"), null, new MastodonClientOptions { HttpClient = httpClient });

        await client.GetDetailAsync(DetailPath);

        handler.Requests.Single().Header("Authorization").Should().BeNull();
    }

    [Fact]
    public async Task EachRequest_CarriesTheUserAgentAndAcceptsJson() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var userAgent = $"TestApp/2.1 {MastoSharpInfo.UserAgent}";
        var client = CreateClient(httpClient, new MastodonClientOptions { UserAgent = userAgent });

        await client.GetDetailAsync(DetailPath);

        var request = handler.Requests.Single();
        request.Header("User-Agent").Should().Be(userAgent);
        request.Header("Accept").Should().Be("application/json");
    }

    [Fact]
    public async Task TheDefaultUserAgent_IsTheLibrarys() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);

        await client.GetDetailAsync(DetailPath);

        handler.Requests.Single().Header("User-Agent").Should().Be(MastoSharpInfo.UserAgent);
    }

    [Fact]
    public async Task AResponse_IsReadThroughTheContext() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);

        var detail = await client.Http.GetAsync(
            DetailPath, null, MastodonJsonContext.Default.ValidationErrorDetail, CancellationToken.None);

        detail.Should().Be(new ValidationErrorDetail { Error = "ERR_X", Description = "a description" });
    }

    [Fact]
    public async Task TheQuery_IsWrittenInSnakeCase_WithArraysAndWithoutNulls() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);
        var query = new QueryBuilder()
            .Add("MaxId", "109")
            .Add("SinceId", (string?)null)
            .Add("OnlyMedia", true)
            .Add("Limit", 40)
            .AddArray("Types", ["mention", "follow"]);

        await client.GetDetailAsync(DetailPath, query);

        handler.Requests.Single().Uri.Query
            .Should().Be("?max_id=109&only_media=true&limit=40&types[]=mention&types[]=follow");
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("POST")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task AJsonBody_IsSentWithEachMethod_InSnakeCase(string method) {
        var httpMethod = new HttpMethod(method);
        handler.On(httpMethod, DetailUri).WithBody(DetailBody);
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);
        var body = new ErrorResponse { Error = "e", ErrorDescription = "d" };

        await client.Http.SendJsonAsync(
            httpMethod, DetailPath, body, InternalJsonContext.Default.ErrorResponse,
            MastodonJsonContext.Default.ValidationErrorDetail, CancellationToken.None);

        var request = handler.Requests.Single();
        request.Method.Should().Be(httpMethod);
        request.Header("Content-Type").Should().StartWith("application/json");
        JsonDocument.Parse(request.Body!).RootElement.GetProperty("error_description").GetString().Should().Be("d");
    }

    [Fact]
    public void TheContextsNamingPolicy_WritesPascalCaseAsSnakeCase() {
        var policy = MastodonJsonContext.Default.Options.PropertyNamingPolicy!;

        policy.ConvertName("SpoilerText").Should().Be("spoiler_text");
        policy.ConvertName("InReplyToAccountId").Should().Be("in_reply_to_account_id");
        QueryBuilder.WireName("SpoilerText").Should().Be("spoiler_text");
    }

    [Fact]
    public async Task ARequestWithNoResponseBody_Succeeds() {
        handler.On(HttpMethod.Delete, DetailUri).WithBody("{}");
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);

        await client.Http.SendAsync(HttpMethod.Delete, DetailPath, null, null, CancellationToken.None);

        handler.Requests.Single().Method.Should().Be(HttpMethod.Delete);
    }

    [Fact]
    public async Task TwentyParallelRequests_OnOneClient_AllSucceed() {
        handler.On(HttpMethod.Get, DetailUri)
            .WithBody(DetailBody)
            .WithDelay(TimeSpan.FromMilliseconds(20))
            .WithHeader("X-RateLimit-Limit", "300")
            .WithHeader("X-RateLimit-Remaining", "250")
            .WithHeader("X-RateLimit-Reset", "2026-12-04T12:00:00.000Z");
        using var httpClient = handler.CreateClient();
        var client = CreateClient(httpClient);

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(index => client.Http.GetAsync(
            DetailPath, new QueryBuilder().Add("Index", index), MastodonJsonContext.Default.ValidationErrorDetail,
            CancellationToken.None)));

        results.Should().HaveCount(20).And.AllSatisfy(detail => detail.Error.Should().Be("ERR_X"));
        handler.Requests.Should().HaveCount(20)
            .And.AllSatisfy(request => request.Header("Authorization").Should().Be($"Bearer {Token}"));
        handler.Requests.Select(request => request.Uri.Query).Should().OnlyHaveUniqueItems();
        client.LastRateLimit.Should().Be(
            new RateLimitStatus(300, 250, new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public async Task TheToken_NeverReachesALogOrAnExceptionMessage() {
        handler.On(HttpMethod.Get, DetailUri).WithBody(DetailBody);
        handler.On(HttpMethod.Get, "https://social.example.com/api/v1/unauthorized")
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");
        handler.On(HttpMethod.Get, "https://social.example.com/api/v1/unreachable")
            .Throws(new HttpRequestException("Connection refused (social.example.com:443)"));
        handler.On(HttpMethod.Get, "https://social.example.com/api/v1/malformed").WithBody("<html>not json</html>");
        using var httpClient = handler.CreateClient();
        using var logs = new CapturingLoggerProvider();
        var client = CreateClient(httpClient, new MastodonClientOptions { LoggerFactory = logs });
        var detailType = MastodonJsonContext.Default.ValidationErrorDetail;
        var token = CancellationToken.None;

        await client.Http.GetAsync(DetailPath, null, detailType, token);
        var failures = new[] {
            await Record.ExceptionAsync(() => client.Http.GetAsync("/api/v1/unauthorized", null, detailType, token)),
            await Record.ExceptionAsync(() => client.Http.GetAsync("/api/v1/unreachable", null, detailType, token)),
            await Record.ExceptionAsync(() => client.Http.GetAsync("/api/v1/malformed", null, detailType, token)),
        };

        logs.Lines.Should().NotBeEmpty().And.AllSatisfy(line => line.Should().NotContain(Token));
        failures.Should().AllBeAssignableTo<MastodonException>()
            .And.AllSatisfy(failure => failure.ToString().Should().NotContain(Token));
        client.ToString().Should().NotContain(Token);
    }

    private static MastodonClient CreateClient(HttpClient httpClient, MastodonClientOptions? options = null) =>
        new(new Uri("https://social.example.com"), Token,
            (options ?? new MastodonClientOptions()) with { HttpClient = httpClient });
}
