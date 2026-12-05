using System.Net;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Streaming;

public class StreamingApiTests {
    private readonly FakeHttpHandler handler = new();

    [Theory]
    [InlineData("https://social.example.com", "wss://social.example.com/api/v1/streaming")]
    [InlineData("http://127.0.0.1:3000", "ws://127.0.0.1:3000/api/v1/streaming")]
    [InlineData("https://social.example.com:8443/some/path", "wss://social.example.com:8443/api/v1/streaming")]
    public void TheAddress_IsTheBaseUrisHost_OverWebSockets(string baseUri, string expected) =>
        StreamingApi.GetStreamingUri(new Uri(baseUri), instance: null).AbsoluteUri.Should().Be(expected);

    [Theory]
    [InlineData("wss://streaming.example.com", "wss://streaming.example.com/api/v1/streaming")]
    [InlineData("https://streaming.example.com:4000", "wss://streaming.example.com:4000/api/v1/streaming")]
    [InlineData("", "wss://social.example.com/api/v1/streaming")]
    [InlineData("/relative", "wss://social.example.com/api/v1/streaming")]
    public void TheInstancesStreamingAddress_WinsWhenItIsOne(string streaming, string expected) {
        var instance = new Instance {
            Configuration = new InstanceConfiguration { Urls = new InstanceUrls { Streaming = streaming } },
        };

        StreamingApi.GetStreamingUri(new Uri("https://social.example.com/"), instance)
            .AbsoluteUri.Should().Be(expected);
    }

    [Fact]
    public async Task APlainHttpGoToSocialsOwnWssAddress_IsUsedOverWs() {
        // GoToSocial served over plain HTTP still gives its streaming address as wss:// on its own
        // host and port, where nothing speaks TLS.
        var instance = System.Text.Json.JsonSerializer.Deserialize(
            Fixture.Read("gotosocial/instance-v2-plain-http.json"), MastodonJsonContext.Default.Instance)!;
        instance.Configuration.Urls.Streaming.Should().Be("wss://localhost:8080");
        var transport = new InMemoryStreamingTransport();
        var client = new MastodonClient(
            new Uri("http://localhost:8080"), "token",
            new MastodonClientOptions { HttpClient = handler.CreateClient() });

        await using var connection = await client.Streaming.ConnectAsync(new StreamingOptions {
            Instance = instance,
            Transport = transport,
            Multiplex = MultiplexMode.Multiplexed,
        });
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        transport.Connections.Single().AbsoluteUri.Should().Be("ws://localhost:8080/api/v1/streaming");
    }

    [Theory]
    [InlineData("http://localhost:8080", "wss://LOCALHOST:8080", "ws://localhost:8080/api/v1/streaming")]
    [InlineData("http://localhost:8080", "wss://localhost:8443", "wss://localhost:8443/api/v1/streaming")]
    [InlineData("http://localhost:8080", "wss://localhost", "wss://localhost/api/v1/streaming")]
    [InlineData("http://localhost:8080", "wss://example.org:8080", "wss://example.org:8080/api/v1/streaming")]
    [InlineData("http://localhost:8080", "https://localhost:8080", "wss://localhost:8080/api/v1/streaming")]
    [InlineData("https://localhost:8080", "wss://localhost:8080", "wss://localhost:8080/api/v1/streaming")]
    public void OnlyAWssAddressOnAnHttpClientsOwnHostAndPort_IsUsedOverWs(
        string baseUri, string streaming, string expected) {
        var instance = new Instance {
            Configuration = new InstanceConfiguration { Urls = new InstanceUrls { Streaming = streaming } },
        };

        StreamingApi.GetStreamingUri(new Uri(baseUri), instance).AbsoluteUri.Should().Be(expected);
    }

    [Fact]
    public async Task TheLegacyInstancesStreamingAddress_IsUsed() {
        var legacy = System.Text.Json.JsonSerializer.Deserialize(
            Fixture.Read("mastodon/instance-v1.json"), MastodonJsonContext.Default.LegacyInstance)!;
        var transport = new InMemoryStreamingTransport();
        var client = handler.CreateMastodonClient();

        await using var connection = await client.Streaming.ConnectAsync(new StreamingOptions {
            Instance = legacy.ToInstance(),
            Transport = transport,
            Multiplex = MultiplexMode.Multiplexed,
        });
        await using var reader = new StreamEventReader(connection);
        await reader.NextAsync<ConnectedEvent>();

        transport.Connections.Single().Host.Should().Be(new Uri(legacy.Urls.StreamingApi).Host);
    }

    [Fact]
    public async Task IsHealthy_AsksTheStreamingHealthEndpoint() {
        handler.On(HttpMethod.Get, "https://social.example.com/api/v1/streaming/health").WithBody("OK");

        (await handler.CreateMastodonClient().Streaming.IsHealthyAsync()).Should().BeTrue();

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be("https://social.example.com/api/v1/streaming/health");
    }

    [Fact]
    public async Task IsHealthy_AsksTheInstancesStreamingHost() {
        handler.On(HttpMethod.Get, "https://streaming.example.com/api/v1/streaming/health").WithBody("OK");
        var instance = new Instance {
            Configuration = new InstanceConfiguration {
                Urls = new InstanceUrls { Streaming = "wss://streaming.example.com" },
            },
        };

        (await handler.CreateMastodonClient().Streaming.IsHealthyAsync(new StreamingOptions { Instance = instance }))
            .Should().BeTrue();
    }

    [Fact]
    public async Task IsHealthy_IsFalse_OnAnErrorStatus() {
        handler.On(HttpMethod.Get, "https://social.example.com/api/v1/streaming/health")
            .WithStatus(HttpStatusCode.ServiceUnavailable);

        (await handler.CreateMastodonClient().Streaming.IsHealthyAsync()).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ConnectAsync_RefusesABufferBelowOne(int bufferSize) =>
        await FluentActions.Awaiting(() => handler.CreateMastodonClient().Streaming.ConnectAsync(
                new StreamingOptions { BufferSize = bufferSize, Multiplex = MultiplexMode.Multiplexed }))
            .Should().ThrowAsync<ArgumentException>();

    [Fact]
    public async Task ConnectAsync_RefusesANonPositiveDelay() =>
        await FluentActions.Awaiting(() => handler.CreateMastodonClient().Streaming.ConnectAsync(
                new StreamingOptions { MaxReconnectDelay = TimeSpan.Zero, Multiplex = MultiplexMode.Multiplexed }))
            .Should().ThrowAsync<ArgumentException>();

    [Fact]
    public void StreamNames_AreEqualByValue_AndRefuseEmptyValues() {
        StreamName.Hashtag("#cats").Should().Be(StreamName.Hashtag("cats"));
        StreamName.Hashtag("cats").Should().NotBe(StreamName.HashtagLocal("cats"));
        StreamName.List("12").Should().Be(StreamName.List("12"));
        StreamName.List("12").Should().NotBe(StreamName.List("13"));
        StreamName.User.ToString().Should().Be("user");
        StreamName.Hashtag("cats").ToString().Should().Be("hashtag cats");

        FluentActions.Invoking(() => StreamName.Hashtag("#")).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => StreamName.List(" ")).Should().Throw<ArgumentException>();
    }
}
