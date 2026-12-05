using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Servers;

/// <summary>
/// A split-domain server: handles on <c>example.com</c>, the API on <c>social.example.com</c>.
/// </summary>
public class SplitDomainTests {
    private const string Domain = "example.com";
    private const string ApiHost = "social.example.com";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task NodeInfoOnTheDomain_LinksToTheApiHost() {
        handler.WithNodeInfo(Domain, "mastodon/nodeinfo-links-split.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(ApiHost, "mastodon/instance-v2.json");

        var info = await Detect(Domain);

        AssertSplit(info);
    }

    [Fact]
    public async Task NodeInfoOnTheDomain_RedirectingToTheApiHost_IsFollowed() {
        handler.On(HttpMethod.Get, $"https://{Domain}/.well-known/nodeinfo")
            .RedirectsTo($"https://{ApiHost}/.well-known/nodeinfo");
        handler.WithNodeInfo(ApiHost, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(ApiHost, "mastodon/instance-v2.json");

        var info = await Detect(Domain);

        AssertSplit(info);
    }

    [Fact]
    public async Task WithoutNodeInfoOnTheDomain_HostMeta_NamesTheApiHost() {
        handler.On(HttpMethod.Get, $"https://{Domain}/.well-known/host-meta").WithFixture("mastodon/host-meta.xml");
        handler.WithNodeInfo(ApiHost, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(ApiHost, "mastodon/instance-v2.json");

        var info = await Detect(Domain);

        AssertSplit(info);
        handler.Requests.Single(request => request.Uri.AbsolutePath == "/.well-known/host-meta")
            .Header("Accept").Should().StartWith("application/xrd+xml");
    }

    [Fact]
    public async Task AHostMetaInJson_IsReadToo() {
        handler.On(HttpMethod.Get, $"https://{Domain}/.well-known/host-meta")
            .WithBody($$"""{"links":[{"rel":"lrdd","template":"https://{{ApiHost}}/.well-known/webfinger?resource={uri}"}]}""");
        handler.WithInstanceV2(ApiHost, "mastodon/instance-v2.json");

        var info = await Detect(Domain);

        AssertSplit(info);
    }

    [Fact]
    public async Task AHandle_IsResolvedThroughWebFingerOnItsDomain() {
        handler.On(HttpMethod.Get, $"https://{Domain}/.well-known/webfinger").WithFixture("mastodon/webfinger.json");
        handler.WithNodeInfo(ApiHost, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(ApiHost, "mastodon/instance-v2.json");

        var info = await Detect("@alice@example.com");

        AssertSplit(info);
        var webFinger = handler.Requests.Single(request => request.Uri.AbsolutePath == "/.well-known/webfinger");
        webFinger.Uri.Host.Should().Be(Domain);
        Uri.UnescapeDataString(webFinger.Uri.Query).Should().Be("?resource=acct:alice@example.com");
    }

    [Fact]
    public async Task AHandle_FallsBackToHostMeta_WhenWebFingerFails() {
        handler.On(HttpMethod.Get, $"https://{Domain}/.well-known/host-meta").WithFixture("mastodon/host-meta.xml");
        handler.WithInstanceV2(ApiHost, "mastodon/instance-v2.json");

        var info = await Detect("alice@example.com");

        AssertSplit(info);
    }

    [Fact]
    public async Task WhenTheApiHostHasNoInstance_TheTypedHostsIsUsed() {
        handler.WithNodeInfo(Domain, "mastodon/nodeinfo-links-split.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(Domain, "mastodon/instance-v2.json");

        var info = await Detect(Domain);

        info.ApiBaseUri.Should().Be(new Uri($"https://{Domain}/"));
    }

    [Fact]
    public async Task WhenTheApiHostIsDownForNow_ItsFailureIsKept_NotTheTypedHosts404() {
        // The typed host has no API and answers 404 (the fake handler's answer to any other path).
        handler.WithNodeInfo(Domain, "mastodon/nodeinfo-links-split.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{ApiHost}/api/v2/instance")
            .WithStatus(System.Net.HttpStatusCode.ServiceUnavailable).WithBody("{}");
        handler.On(HttpMethod.Get, $"https://{ApiHost}/api/v1/instance")
            .WithStatus(System.Net.HttpStatusCode.ServiceUnavailable).WithBody("{}");

        var act = () => Detect(Domain);

        var exception = (await act.Should().ThrowAsync<MastodonServerException>()).Which;
        exception.IsTransient.Should().BeTrue();
        handler.Requests.Should().Contain(request =>
            request.Uri.AbsoluteUri == $"https://{Domain}/api/v1/instance");
    }

    [Fact]
    public async Task AOneHostServer_HasTheSameApiHostAndAccountDomain() {
        handler.WithNodeInfo(ApiHost, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{ApiHost}/api/v2/instance")
            .WithBody(Fixture.Read("mastodon/instance-v2.json")
                .Replace("\"domain\": \"example.com\"", $"\"domain\": \"{ApiHost}\"", StringComparison.Ordinal));

        var info = await Detect(ApiHost);

        info.ApiBaseUri.Should().Be(new Uri($"https://{ApiHost}/"));
        info.AccountDomain.Should().Be(ApiHost);
        handler.Requests.Should().NotContain(request => request.Uri.Host == Domain);
    }

    [Fact]
    public async Task GoToSocial_NamesItsHandlesDomain_InAccountDomain_NotInDomain() {
        // GoToSocial's domain is its host; account_domain is the domain in its handles.
        handler.WithInstanceV2("gts.example.org", "gotosocial/instance-v2.json");

        var info = await Detect("gts.example.org");

        info.Software.Should().Be(ServerSoftware.GoToSocial);
        info.ApiBaseUri.Should().Be(new Uri("https://gts.example.org/"));
        info.Instance!.Domain.Should().Be("gts.example.org");
        info.AccountDomain.Should().Be("example.org");
    }

    [Fact]
    public async Task GoToSocial_OnlyWithTheV1Document_NamesItsHandlesDomainToo() {
        handler.WithInstanceV1("gts.example.org", "gotosocial/instance-v1.json");

        var info = await Detect("gts.example.org");

        info.Instance!.Domain.Should().Be("gts.example.org");
        info.AccountDomain.Should().Be("example.org");
    }

    private static void AssertSplit(ServerInfo info) {
        info.Software.Should().Be(ServerSoftware.Mastodon);
        info.ApiBaseUri.Should().Be(new Uri($"https://{ApiHost}/"));
        info.AccountDomain.Should().Be(Domain);
    }

    private Task<ServerInfo> Detect(string address) =>
        new ServerDetector(handler.CreateOptions()).DetectAsync(address);
}
