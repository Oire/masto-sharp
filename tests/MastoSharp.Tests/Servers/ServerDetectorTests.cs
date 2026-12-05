using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Servers;

public class ServerDetectorTests {
    private const string Host = "social.example.com";

    private readonly FakeHttpHandler handler = new();

    public static TheoryData<string, string, string> OtherServers => new() {
        { "friendica", "friendica", "2024.12" },
        { "mitra", "mitra", "4.12.0" },
        { "iceshrimp", "Iceshrimp.NET", "2025.1-beta6" },
        { "sharkey", "sharkey", "2025.4.3" },
        { "pixelfed", "pixelfed", "0.12.6" },
        { "fedibird", "fedibird", "0.1" },
    };

    [Fact]
    public async Task Mastodon_IsNamed_WithItsVersionApiVersionAndHosts() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Mastodon);
        info.SoftwareName.Should().Be("mastodon");
        info.RawVersion.Should().Be("5.0.0");
        info.Version.Should().Be(new ServerVersion(5, 0, 0));
        info.MastodonApiVersion.Should().Be(12);
        info.ApiBaseUri.Should().Be(new Uri("https://social.example.com/"));
        info.AccountDomain.Should().Be("example.com");
        info.Instance!.Title.Should().Be("Example Social");
        info.PostFormats.Should().BeEmpty();
    }

    [Fact]
    public async Task NodeInfo20Only_IsRead() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");

        await Detect(Host);

        handler.Requests.Select(request => request.Uri.AbsolutePath).Should().Contain("/nodeinfo/2.0");
    }

    [Fact]
    public async Task GoToSocial_IsNamed_FromNodeInfo21_WithItsPostFormats() {
        handler.WithNodeInfo(Host, "gotosocial/nodeinfo-links.json", "gotosocial/nodeinfo.json", "2.1")
            .WithInstanceV2(Host, "gotosocial/instance-v2.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.GoToSocial);
        info.Version!.ToString().Should().Be("0.20.1+git-abc1234");
        info.MastodonApiVersion.Should().BeNull();
        info.AccountDomain.Should().Be("example.org");
        info.PostFormats.Should().Equal(StatusContentType.PlainText, StatusContentType.Markdown);

        var paths = handler.Requests.Select(request => request.Uri.AbsolutePath).ToList();
        paths.Should().Contain("/nodeinfo/2.1").And.NotContain("/nodeinfo/2.0");
    }

    [Fact]
    public async Task Akkoma_IsNamed_FromNodeInfo_WithTheInstanceV1Fallback_AndItsPostFormats() {
        handler.WithNodeInfo(Host, "akkoma/nodeinfo-links.json", "akkoma/nodeinfo.json", "2.1")
            .WithInstanceV1(Host, "akkoma/instance-v1.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Akkoma);
        info.RawVersion.Should().Be("3.15.2-12-gabc1234-develop");
        info.Version!.CommitsSinceRelease.Should().Be(12);
        info.AccountDomain.Should().Be("akko.example.org");
        info.Instance!.Configuration.Urls.Streaming.Should().Be("wss://akko.example.org");
        info.PostFormats.Should().Equal(
            StatusContentType.PlainText, StatusContentType.Html, StatusContentType.Markdown,
            StatusContentType.BBCode, StatusContentType.MisskeyMarkdown);
    }

    [Fact]
    public async Task Pleroma_IsNamed_FromNodeInfo() {
        handler.WithNodeInfo(Host, "pleroma/nodeinfo-links.json", "pleroma/nodeinfo.json", "2.1")
            .WithInstanceV1(Host, "pleroma/instance-v1.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Pleroma);
        info.Version.Should().Be(new ServerVersion(2, 7, 0));
        info.AccountDomain.Should().Be("pleroma.example.org");
        info.PostFormats.Should().HaveCount(4).And.Contain(StatusContentType.BBCode);
    }

    [Fact]
    public async Task GlitchSoc_IsMastodon_WithItsLabelAndPostFormats() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo-glitch.json")
            .WithInstanceV2(Host, "mastodon/instance-v2-glitch.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Mastodon);
        info.Version!.Build.Should().Be("glitch");
        info.PostFormats.Should().Equal(
            StatusContentType.PlainText, StatusContentType.Markdown, StatusContentType.Html);
    }

    [Fact]
    public async Task Hometown_IsMastodon_WithItsLabel() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo-hometown.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Mastodon);
        info.Version!.Build.Should().Be("hometown-1.1.2");
        info.Version.IsAtLeast(4, 4, 10).Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(OtherServers))]
    public async Task TheOtherServers_AreNamed(string folder, string name, string version) {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", $"{folder}/nodeinfo.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.SoftwareName.Should().Be(name);
        info.RawVersion.Should().Be(version);
        info.Software.Should().Be(ServerSoftware.FromName(name));
        info.Version.Should().NotBeNull();
    }

    [Fact]
    public async Task TheOtherServers_ReadAsTheirKnownValues() {
        foreach (var (folder, expected) in new[] {
                     ("friendica", ServerSoftware.Friendica), ("mitra", ServerSoftware.Mitra),
                     ("iceshrimp", ServerSoftware.IceshrimpNet), ("sharkey", ServerSoftware.Sharkey),
                     ("pixelfed", ServerSoftware.Pixelfed), ("fedibird", ServerSoftware.Fedibird),
                 }) {
            var other = new FakeHttpHandler()
                .WithNodeInfo(Host, "mastodon/nodeinfo-links.json", $"{folder}/nodeinfo.json")
                .WithInstanceV2(Host, "mastodon/instance-v2.json");

            var info = await new ServerDetector(other.CreateOptions()).DetectAsync(Host);

            info.Software.Should().Be(expected);
        }
    }

    [Fact]
    public async Task AnUnknownName_IsKeptAsReported() {
        handler.On(HttpMethod.Get, $"https://{Host}/.well-known/nodeinfo").WithFixture("mastodon/nodeinfo-links.json");
        handler.On(HttpMethod.Get, $"https://{Host}/nodeinfo/2.0")
            .WithBody("""{"version":"2.0","software":{"name":"ExampleSoft","version":"1.4.2"}}""");
        handler.WithInstanceV2(Host, "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.SoftwareName.Should().Be("ExampleSoft");
        info.Software.Value.Should().Be("ExampleSoft");
        info.Software.Should().NotBe(ServerSoftware.Mastodon).And.NotBe(ServerSoftware.Unidentified);
        info.Version.Should().Be(new ServerVersion(1, 4, 2));
    }

    [Fact]
    public async Task AKnownNameInOtherLetterCase_ReadsAsTheKnownValue() {
        handler.On(HttpMethod.Get, $"https://{Host}/.well-known/nodeinfo").WithFixture("mastodon/nodeinfo-links.json");
        handler.On(HttpMethod.Get, $"https://{Host}/nodeinfo/2.0")
            .WithBody("""{"version":"2.0","software":{"name":"GoToSocial","version":"0.20.1"}}""");
        handler.WithInstanceV2(Host, "gotosocial/instance-v2.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.GoToSocial);
        info.SoftwareName.Should().Be("GoToSocial");
    }

    [Fact]
    public async Task Misskey_IsReported_AsNotServingMastodonsApi() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "misskey/nodeinfo.json");

        var act = () => Detect(Host);

        var exception = (await act.Should().ThrowAsync<MastodonApiNotSupportedException>()).Which;
        exception.Software.Should().Be(ServerSoftware.Misskey);
        exception.SoftwareName.Should().Be("misskey");
        exception.RawVersion.Should().Be("2025.11.0");
        exception.Message.Should().Contain("misskey 2025.11.0");
        exception.InnerException.Should().BeOfType<MastodonNotFoundException>();
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task AKnownServer_WhoseApiFailsForNow_KeepsThatFailure_NotUnsupported(HttpStatusCode status) {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{Host}/api/v2/instance").WithStatus(status).WithBody("{}");
        handler.On(HttpMethod.Get, $"https://{Host}/api/v1/instance").WithStatus(status).WithBody("{}");

        var act = () => Detect(Host);

        var exception = (await act.Should().ThrowAsync<MastodonException>()).Which;
        exception.Should().NotBeOfType<MastodonApiNotSupportedException>();
        exception.IsTransient.Should().BeTrue();
    }

    [Fact]
    public async Task AKnownServer_WhoseApiTimesOut_KeepsTheConnectionFailure() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{Host}/api/v2/instance").Throws(new HttpRequestException("Timed out"));
        handler.On(HttpMethod.Get, $"https://{Host}/api/v1/instance").Throws(new HttpRequestException("Timed out"));

        var act = () => Detect(Host);

        await act.Should().ThrowAsync<MastodonConnectionException>();
    }

    [Fact]
    public async Task AnHttpsAddress_NeverMovesToAnHttpHost_ItsNodeInfoLinksTo() {
        handler.On(HttpMethod.Get, $"https://{Host}/.well-known/nodeinfo")
            .WithBody("""{"links":[{"rel":"http://nodeinfo.diaspora.software/ns/schema/2.0","href":"http://api.example.com/nodeinfo/2.0"}]}""");
        handler.On(HttpMethod.Get, "http://api.example.com/nodeinfo/2.0").WithFixture("mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, "http://api.example.com/api/v2/instance").WithFixture("mastodon/instance-v2.json");
        handler.WithInstanceV2("api.example.com", "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.ApiBaseUri.Should().Be(new Uri("https://api.example.com/"));
        handler.Requests.Should().NotContain(request =>
            request.Uri.Scheme == Uri.UriSchemeHttp
            && request.Uri.AbsolutePath.StartsWith("/api/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnHttpsAddress_NeverMovesToAnHttpHost_ItsHostMetaNames() {
        handler.On(HttpMethod.Get, $"https://{Host}/.well-known/host-meta")
            .WithBody("""{"links":[{"rel":"lrdd","template":"http://api.example.com/.well-known/webfinger?resource={uri}"}]}""");
        handler.On(HttpMethod.Get, "http://api.example.com/api/v2/instance").WithFixture("mastodon/instance-v2.json");
        handler.WithInstanceV2("api.example.com", "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.ApiBaseUri.Should().Be(new Uri("https://api.example.com/"));
        handler.Requests.Should().NotContain(request => request.Uri.Scheme == Uri.UriSchemeHttp);
    }

    [Fact]
    public async Task WithoutNodeInfo_TheInstanceV1Fallback_NamesMastodon() {
        handler.WithInstanceV1(Host, "mastodon/instance-v1.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Mastodon);
        info.SoftwareName.Should().Be("mastodon");
        info.Version.Should().Be(new ServerVersion(3, 5, 3));
        info.AccountDomain.Should().Be("example.com");
        info.Instance!.Rules.Should().ContainSingle();
    }

    [Fact]
    public async Task WithoutNodeInfo_AkkomasCompatibleVersion_NamesAkkoma() {
        handler.WithInstanceV1(Host, "akkoma/instance-v1.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Akkoma);
        info.SoftwareName.Should().Be("Akkoma");
        info.RawVersion.Should().Be("2.7.2 (compatible; Akkoma 3.15.2)");
        info.Version.Should().Be(new ServerVersion(3, 15, 2));
    }

    [Fact]
    public async Task WithoutNodeInfo_SharkeysCompatibleVersion_NamesSharkey_WithItsOwnVersion() {
        handler.WithInstanceV1(Host, "sharkey/instance-v1.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Sharkey);
        info.SoftwareName.Should().Be("Sharkey");
        info.RawVersion.Should().Be("3.0.0 (compatible; Sharkey 2025.4.8; like Akkoma)");
        info.Version.Should().Be(new ServerVersion(2025, 4, 8));
    }

    [Fact]
    public async Task WithoutNodeInfo_GoToSocial_IsNamedByItsSourceUrl() {
        handler.WithInstanceV2(Host, "gotosocial/instance-v2.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.GoToSocial);
        info.SoftwareName.Should().Be("gotosocial");
        info.Version.Should().Be(new ServerVersion(0, 20, 1) { Build = "git-abc1234" });
    }

    [Fact]
    public async Task WithoutNodeInfoOrSourceUrl_GoToSocial_IsUnidentified_NeverMastodon() {
        handler.WithInstanceV1(Host, "gotosocial/instance-v1.json");

        var info = await Detect(Host);

        info.Software.Should().Be(ServerSoftware.Unidentified);
        info.Software.Should().Be(default(ServerSoftware));
        info.SoftwareName.Should().BeEmpty();
        info.Version.Should().Be(new ServerVersion(0, 20, 1));
        info.PostFormats.Should().Equal(StatusContentType.PlainText, StatusContentType.Markdown);
    }

    [Fact]
    public async Task WhenNothingAnswers_TheLastFailureIsThrown() {
        var act = () => Detect(Host);

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task WhenNoConnectionSucceeds_AConnectionExceptionIsThrown() {
        foreach (var path in new[] { "/.well-known/nodeinfo", "/.well-known/host-meta", "/api/v2/instance", "/api/v1/instance" }) {
            handler.On(HttpMethod.Get, $"https://{Host}{path}").Throws(new HttpRequestException("Connection refused"));
        }

        var act = () => Detect(Host);

        await act.Should().ThrowAsync<MastodonConnectionException>();
    }

    [Fact]
    public async Task AnInstanceAnsweringWithHtml_FallsThroughToV1() {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json");
        handler.On(HttpMethod.Get, $"https://{Host}/api/v2/instance").WithBody("<html><body>Not here</body></html>");
        handler.WithInstanceV1(Host, "mastodon/instance-v1.json");

        var info = await Detect(Host);

        info.Instance!.Configuration.Urls.Streaming.Should().Be("wss://streaming.example.com");
    }

    [Theory]
    [InlineData("social.example.com")]
    [InlineData("  social.example.com  ")]
    [InlineData("https://social.example.com/@alice")]
    [InlineData("@alice@social.example.com")]
    [InlineData("alice@social.example.com")]
    public async Task EveryFormOfAddress_ReachesTheHost(string address) {
        handler.WithNodeInfo(Host, "mastodon/nodeinfo-links.json", "mastodon/nodeinfo.json")
            .WithInstanceV2(Host, "mastodon/instance-v2.json");

        var info = await Detect(address);

        info.ApiBaseUri.Should().Be(new Uri("https://social.example.com/"));
    }

    [Fact]
    public async Task AnHttpAddress_KeepsItsSchemeAndPort() {
        handler.On(HttpMethod.Get, "http://localhost:3000/api/v2/instance").WithFixture("mastodon/instance-v2.json");

        var info = await Detect("http://localhost:3000");

        info.ApiBaseUri.Should().Be(new Uri("http://localhost:3000/"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ftp://social.example.com")]
    [InlineData("https://")]
    public async Task AnAddressThatIsNotOne_IsRefused(string address) {
        var act = () => Detect(address);

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task TheCallersCancellation_StaysACancellation() {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => new ServerDetector(handler.CreateOptions()).DetectAsync(Host, cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ADetectedServer_RoundTripsThroughTheContext() {
        handler.WithNodeInfo(Host, "akkoma/nodeinfo-links.json", "akkoma/nodeinfo.json", "2.1")
            .WithInstanceV1(Host, "akkoma/instance-v1.json");
        var info = await Detect(Host);
        var type = MastodonJsonContext.Default.ServerInfo;

        var first = JsonSerializer.Serialize(info, type);
        var read = JsonSerializer.Deserialize(first, type)!;
        var second = JsonSerializer.Serialize(read, type);

        second.Should().Be(first);
        read.Software.Should().Be(ServerSoftware.Akkoma);
        read.Version.Should().Be(info.Version!);
        read.ApiBaseUri.Should().Be(info.ApiBaseUri);
        read.PostFormats.Should().Equal(info.PostFormats);
    }

    [Fact]
    public async Task ARedirectedInstance_IsServedByTheHostItEndsOn() {
        handler.On(HttpMethod.Get, $"https://{Host}/api/v2/instance")
            .RedirectsTo("https://api.example.com/api/v2/instance");
        handler.WithInstanceV2("api.example.com", "mastodon/instance-v2.json");

        var info = await Detect(Host);

        info.ApiBaseUri.Should().Be(new Uri("https://api.example.com/"));
    }

    private Task<ServerInfo> Detect(string address) =>
        new ServerDetector(handler.CreateOptions()).DetectAsync(address);
}
