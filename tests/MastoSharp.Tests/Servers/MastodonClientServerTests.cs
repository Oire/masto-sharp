using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Servers;

/// <summary><see cref="MastodonClient.GetServerAsync"/>: the given server, or one detection, kept.</summary>
public class MastodonClientServerTests {
    private const string Host = "social.example.com";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task AGivenServer_IsUsed_WithNoRequest() {
        var given = new ServerInfo { Software = ServerSoftware.Akkoma, ApiBaseUri = new Uri($"https://{Host}/") };
        var client = handler.CreateMastodonClient(options: new MastodonClientOptions { Server = given });

        client.Server.Should().BeSameAs(given);
        (await client.GetServerAsync()).Should().BeSameAs(given);
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task WithoutAServer_TheClientDetectsItsOwn_AndKeepsIt() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");
        var client = handler.CreateMastodonClient();

        client.Server.Should().BeNull();
        var first = await client.GetServerAsync();
        var requests = handler.Requests.Count;
        var second = await client.GetServerAsync();

        first.Software.Should().Be(ServerSoftware.Mastodon);
        second.Should().BeSameAs(first);
        client.Server.Should().BeSameAs(first);
        handler.Requests.Should().HaveCount(requests);
    }

    [Fact]
    public async Task TwentyParallelCallers_ShareOneDetection() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{Host}/api/v2/instance")
            .WithFixture("mastodon/instance-v2.json")
            .WithDelay(TimeSpan.FromMilliseconds(100));
        var client = handler.CreateMastodonClient();

        var servers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => client.GetServerAsync())));

        servers.Should().AllSatisfy(server => server.Should().BeSameAs(servers[0]));
        handler.Requests.Count(request => request.Uri.AbsolutePath == "/api/v2/instance").Should().Be(1);
        handler.Requests.Count(request => request.Uri.AbsolutePath == "/.well-known/nodeinfo").Should().Be(1);
    }

    [Fact]
    public async Task AFailedDetection_IsNotKept_AndTheNextCallTriesAgain() {
        var client = handler.CreateMastodonClient();

        var act = () => client.GetServerAsync();
        await act.Should().ThrowAsync<MastodonException>();
        client.Server.Should().BeNull();

        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");

        (await client.GetServerAsync()).Software.Should().Be(ServerSoftware.Mastodon);
    }

    [Fact]
    public async Task ACallersCancellation_StopsItsWait_NotTheDetection() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{Host}/api/v2/instance")
            .WithFixture("mastodon/instance-v2.json")
            .WithDelay(TimeSpan.FromMilliseconds(200));
        var client = handler.CreateMastodonClient();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(20));

        var canceled = () => client.GetServerAsync(cancellation.Token);
        await canceled.Should().ThrowAsync<OperationCanceledException>();

        (await client.GetServerAsync()).Software.Should().Be(ServerSoftware.Mastodon);
        handler.Requests.Count(request => request.Uri.AbsolutePath == "/api/v2/instance").Should().Be(1);
    }
}
