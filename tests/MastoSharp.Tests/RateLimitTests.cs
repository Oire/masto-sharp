using System.Net;
using Microsoft.Extensions.Time.Testing;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests;

public class RateLimitTests {
    private const string Path = "/api/v1/test";
    private const string Uri = "https://social.example.com/api/v1/test";

    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeHttpHandler handler = new();
    private readonly FakeTimeProvider timeProvider = new(Now);

    [Fact]
    public async Task TheHeadersOfASuccess_AreTheLastRateLimit() {
        handler.On(HttpMethod.Get, Uri).WithBody("{}").WithRateLimit(300, 299, "2026-12-04T12:05:00.000Z");
        var client = CreateClient();

        client.LastRateLimit.Should().BeNull();
        await client.GetDetailAsync(Path);

        client.LastRateLimit.Should().Be(new RateLimitStatus(300, 299, Now.AddMinutes(5)));
    }

    [Fact]
    public async Task TheHeadersOfAnError_AreTheLastRateLimit_AndTheExceptions() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.NotFound)
            .WithRateLimit(300, 12, "2026-12-04T12:05:00Z");
        var client = CreateClient();

        var exception = await GetFailureAsync(client);

        var expected = new RateLimitStatus(300, 12, Now.AddMinutes(5));
        client.LastRateLimit.Should().Be(expected);
        exception.Should().BeOfType<MastodonNotFoundException>().Which.RateLimit.Should().Be(expected);
    }

    [Fact]
    public async Task AResponseWithoutTheHeaders_KeepsTheLastRateLimit() {
        handler.On(HttpMethod.Get, Uri).WithBody("{}").WithRateLimit(300, 299, "2026-12-04T12:05:00.000Z");
        handler.On(HttpMethod.Get, "https://social.example.com/api/v1/other").WithBody("{}");
        var client = CreateClient();

        await client.GetDetailAsync(Path);
        await client.GetDetailAsync("/api/v1/other");

        client.LastRateLimit!.Remaining.Should().Be(299);
    }

    [Fact]
    public async Task AResetTimeThatDoesNotParse_IsNull() {
        handler.On(HttpMethod.Get, Uri).WithBody("{}").WithRateLimit(300, 299, "soon");
        var client = CreateClient();

        await client.GetDetailAsync(Path);

        client.LastRateLimit.Should().Be(new RateLimitStatus(300, 299, null));
    }

    [Fact]
    public async Task RetryAfterInSeconds_IsTheDelay() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.TooManyRequests)
            .WithHeader("Retry-After", "120")
            .WithRateLimit(300, 0, "2026-12-04T12:05:00.000Z");

        var exception = await GetFailureAsync(CreateClient());

        var rateLimited = exception.Should().BeOfType<MastodonRateLimitException>().Subject;
        rateLimited.RetryAfter.Should().Be(TimeSpan.FromSeconds(120));
        rateLimited.IsTransient.Should().BeTrue();
    }

    [Fact]
    public async Task RetryAfterAsADate_IsTheTimeUntilIt() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.TooManyRequests)
            .WithHeader("Retry-After", "Fri, 04 Dec 2026 12:01:30 GMT");

        var exception = await GetFailureAsync(CreateClient());

        exception.Should().BeOfType<MastodonRateLimitException>()
            .Which.RetryAfter.Should().Be(TimeSpan.FromSeconds(90));
    }

    [Fact]
    public async Task WithoutRetryAfter_TheDelayIsTheTimeUntilTheReset() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.TooManyRequests)
            .WithRateLimit(300, 0, "2026-12-04T12:04:00.000Z");

        var exception = await GetFailureAsync(CreateClient());

        exception.Should().BeOfType<MastodonRateLimitException>().Which.RetryAfter.Should().Be(TimeSpan.FromMinutes(4));
    }

    [Fact]
    public async Task AResetInThePast_IsNoDelay() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.TooManyRequests)
            .WithRateLimit(300, 0, "2026-12-04T11:59:00.000Z");

        var exception = await GetFailureAsync(CreateClient());

        exception.Should().BeOfType<MastodonRateLimitException>().Which.RetryAfter.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task ARetryAfterDateInThePast_IsNoDelay() {
        handler.On(HttpMethod.Get, Uri)
            .WithStatus(HttpStatusCode.TooManyRequests)
            .WithHeader("Retry-After", "Fri, 04 Dec 2026 11:00:00 GMT");

        var exception = await GetFailureAsync(CreateClient());

        exception.Should().BeOfType<MastodonRateLimitException>().Which.RetryAfter.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task WithNeitherHeader_TheDelayIsUnknown() {
        handler.On(HttpMethod.Get, Uri).WithStatus(HttpStatusCode.TooManyRequests);

        var exception = await GetFailureAsync(CreateClient());

        exception.Should().BeOfType<MastodonRateLimitException>().Which.RetryAfter.Should().BeNull();
    }

    private MastodonClient CreateClient() =>
        handler.CreateMastodonClient(options: new MastodonClientOptions { TimeProvider = timeProvider });

    private static Task<Exception?> GetFailureAsync(MastodonClient client) =>
        Record.ExceptionAsync(() => client.GetDetailAsync(Path));
}
