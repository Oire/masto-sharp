using System.Net;
using System.Text.Json;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Extensions;

/// <summary>
/// <see cref="ReactionsApi"/>: each server's paths, the reactions on a status read into one list
/// whatever field they come in, and the servers without reactions refused before any request.
/// </summary>
public class ReactionsApiTests {
    private const string Host = "social.example.com";
    private const string BaseUri = "https://" + Host;
    private const string StatusId = "S1";

    private readonly FakeHttpHandler handler = new();

    public static TheoryData<string, string, string, string> ReactRoutes => new() {
        // Akkoma, Pleroma and Mitra: Pleroma's paths, a shortcode in colons.
        { "akkoma", "👍", "PUT", "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8D" },
        { "pleroma", "blobcat", "PUT", "/api/v1/pleroma/statuses/S1/reactions/%3Ablobcat%3A" },
        { "pleroma", ":blobcat:", "PUT", "/api/v1/pleroma/statuses/S1/reactions/%3Ablobcat%3A" },
        { "mitra", "👋🏽", "PUT", "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8B%F0%9F%8F%BD" },
        {
            "akkoma", "blobfox@example.org", "PUT",
            "/api/v1/pleroma/statuses/S1/reactions/%3Ablobfox%40example.org%3A"
        },
        // Fedibird: a shortcode bare, a remote one with its server.
        { "fedibird", "👍", "PUT", "/api/v1/statuses/S1/emoji_reactions/%F0%9F%91%8D" },
        { "fedibird", ":blobcat:", "PUT", "/api/v1/statuses/S1/emoji_reactions/blobcat" },
        { "fedibird", "👋🏽", "PUT", "/api/v1/statuses/S1/emoji_reactions/%F0%9F%91%8B%F0%9F%8F%BD" },
        { "fedibird", "blobfox@example.org", "PUT", "/api/v1/statuses/S1/emoji_reactions/blobfox%40example.org" },
        // Iceshrimp.NET, Sharkey and Firefish: react, a shortcode in colons.
        { "Iceshrimp.NET", "👍", "POST", "/api/v1/statuses/S1/react/%F0%9F%91%8D" },
        { "Iceshrimp.NET", "blobcat", "POST", "/api/v1/statuses/S1/react/%3Ablobcat%3A" },
        { "sharkey", "👋🏽", "POST", "/api/v1/statuses/S1/react/%F0%9F%91%8B%F0%9F%8F%BD" },
        { "sharkey", "blobfox@example.org", "POST", "/api/v1/statuses/S1/react/%3Ablobfox%40example.org%3A" },
        { "firefish", ":blobcat:", "POST", "/api/v1/statuses/S1/react/%3Ablobcat%3A" },
    };

    public static TheoryData<string, string, string, string> UnreactRoutes => new() {
        { "akkoma", "👍", "DELETE", "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8D" },
        { "pleroma", "blobcat", "DELETE", "/api/v1/pleroma/statuses/S1/reactions/%3Ablobcat%3A" },
        { "mitra", "👋🏽", "DELETE", "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8B%F0%9F%8F%BD" },
        // Fedibird takes back the user's one reaction, whatever the emoji.
        { "fedibird", "blobcat", "POST", "/api/v1/statuses/S1/emoji_unreaction" },
        { "Iceshrimp.NET", "👋🏽", "POST", "/api/v1/statuses/S1/unreact/%F0%9F%91%8B%F0%9F%8F%BD" },
        { "sharkey", ":blobcat:", "POST", "/api/v1/statuses/S1/unreact/%3Ablobcat%3A" },
        { "firefish", "👍", "POST", "/api/v1/statuses/S1/unreact/%F0%9F%91%8D" },
    };

    [Theory]
    [MemberData(nameof(ReactRoutes))]
    public async Task React_SendsEachServersPath_WithTheEmojiEscaped(
        string software, string emoji, string method, string path) {
        handler.On(new HttpMethod(method), BaseUri + path).WithFixture("pleroma/status-reactions-custom.json");

        var status = await CreateClientFor(software).Reactions.ReactAsync(StatusId, emoji);

        var request = handler.Requests.Single();
        request.Method.Method.Should().Be(method);
        request.Uri.AbsoluteUri.Should().Be(BaseUri + path);
        request.Body.Should().BeNull();
        status.Id.Should().Be("AdXH1aBcDeFgHiJk02");
        status.EmojiReactions.Should().HaveCount(2);
    }

    [Theory]
    [MemberData(nameof(UnreactRoutes))]
    public async Task Unreact_SendsEachServersPath_WithTheEmojiEscaped(
        string software, string emoji, string method, string path) {
        handler.On(new HttpMethod(method), BaseUri + path).WithFixture("pleroma/status-reactions-custom.json");

        var status = await CreateClientFor(software).Reactions.UnreactAsync(StatusId, emoji);

        var request = handler.Requests.Single();
        request.Method.Method.Should().Be(method);
        request.Uri.AbsoluteUri.Should().Be(BaseUri + path);
        request.Body.Should().BeNull();
        status.Id.Should().Be("AdXH1aBcDeFgHiJk02");
    }

    [Fact]
    public async Task React_EscapesTheStatusId() {
        const string uri = BaseUri + "/api/v1/pleroma/statuses/a%2Fb/reactions/%F0%9F%91%8D";
        handler.On(HttpMethod.Put, uri).WithFixture("pleroma/status-reactions-custom.json");

        await CreateClientFor("pleroma").Reactions.ReactAsync("a/b", "👍");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(uri);
    }

    [Fact]
    public async Task React_ToAStatusThatIsNotThere_IsNotFound() {
        handler.On(HttpMethod.Put, BaseUri + "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8D")
            .WithStatus(HttpStatusCode.NotFound)
            .WithBody("""{"error":"Record not found"}""");

        var act = () => CreateClientFor("akkoma").Reactions.ReactAsync(StatusId, "👍");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Theory]
    [InlineData("mastodon", "mastodon")]
    [InlineData("gotosocial", "gotosocial")]
    [InlineData("bonfire", "bonfire")]
    [InlineData("", "software it does not name")]
    public async Task EveryCall_OnAServerWithoutAKnownReactionApi_IsNotSupported_BeforeAnyRequest(
        string software, string named) {
        var reactions = CreateClientFor(software).Reactions;
        Func<Task>[] calls = [
            () => reactions.ReactAsync(StatusId, "👍"),
            () => reactions.UnreactAsync(StatusId, "👍"),
            () => reactions.GetAsync(StatusId),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<NotSupportedException>()).Which.Message.Should().Contain(named);
        }

        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("sharkey")]
    [InlineData("firefish")]
    public async Task Get_OnSharkeyAndFirefish_IsNotSupported_BeforeAnyRequest(string software) {
        var act = () => CreateClientFor(software).Reactions.GetAsync(StatusId);

        (await act.Should().ThrowAsync<NotSupportedException>()).Which.Message.Should().Contain(software);
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task WithoutAServer_TheClientDetectsItOnce_ForEveryCall() {
        handler.WithNodeInfo(Host, "akkoma/nodeinfo-links.json", "akkoma/nodeinfo.json", "2.1")
            .WithInstanceV1(Host, "akkoma/instance-v1.json");
        handler.On(HttpMethod.Put, BaseUri + "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8D")
            .WithFixture("pleroma/status-reactions-custom.json");
        handler.On(HttpMethod.Delete, BaseUri + "/api/v1/pleroma/statuses/S1/reactions/%F0%9F%91%8D")
            .WithFixture("pleroma/status-reactions-custom.json");
        handler.On(HttpMethod.Get, BaseUri + "/api/v1/pleroma/statuses/S1/reactions")
            .WithFixture("pleroma/reactions-by.json");
        var client = handler.CreateMastodonClient();

        await client.Reactions.ReactAsync(StatusId, "👍");
        await client.Reactions.UnreactAsync(StatusId, "👍");
        await client.Reactions.GetAsync(StatusId);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.Reactions.ReactAsync(StatusId, "👍")));

        client.Server!.Software.Should().Be(ServerSoftware.Akkoma);
        handler.Requests.Count(request => request.Uri.AbsolutePath == "/.well-known/nodeinfo").Should().Be(1);
        handler.Requests.Count(request => request.Uri.AbsolutePath.StartsWith("/api/v1/pleroma/", StringComparison.Ordinal))
            .Should().Be(8);
    }

    [Fact]
    public async Task ArgumentsAreChecked_BeforeAnyRequest_AndBeforeDetection() {
        var reactions = handler.CreateMastodonClient().Reactions;

        (await FluentActions.Awaiting(() => reactions.ReactAsync("", "👍")).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("statusId");
        (await FluentActions.Awaiting(() => reactions.UnreactAsync(null!, "👍")).Should().ThrowAsync<ArgumentNullException>())
            .Which.ParamName.Should().Be("statusId");
        (await FluentActions.Awaiting(() => reactions.GetAsync("")).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("statusId");

        foreach (var emoji in new[] { "", " ", "::", ":::", "@." }) {
            (await FluentActions.Awaiting(() => reactions.ReactAsync(StatusId, emoji)).Should().ThrowAsync<ArgumentException>())
                .Which.ParamName.Should().Be("emoji");
            (await FluentActions.Awaiting(() => reactions.UnreactAsync(StatusId, emoji)).Should().ThrowAsync<ArgumentException>())
                .Which.ParamName.Should().Be("emoji");
            (await FluentActions.Awaiting(() => reactions.GetAsync(StatusId, emoji)).Should().ThrowAsync<ArgumentException>())
                .Which.ParamName.Should().Be("emoji");
        }

        (await FluentActions.Awaiting(() => reactions.ReactAsync(StatusId, null!)).Should().ThrowAsync<ArgumentNullException>())
            .Which.ParamName.Should().Be("emoji");
        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("akkoma")]
    [InlineData("pleroma")]
    [InlineData("mitra")]
    public async Task Get_OnPleromasApi_IsOneRequest_ReadIntoTheReactionsWithTheirAccounts(string software) {
        const string uri = BaseUri + "/api/v1/pleroma/statuses/S1/reactions";
        handler.On(HttpMethod.Get, uri).WithFixture("pleroma/reactions-by.json");

        var reactions = await CreateClientFor(software).Reactions.GetAsync(StatusId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(uri);
        reactions.Select(reaction => reaction.Name).Should().Equal("☕", "blobcat");

        var coffee = reactions[0];
        coffee.Count.Should().Be(1);
        coffee.Me.Should().BeTrue();
        coffee.Url.Should().BeNull();
        coffee.Accounts.Should().ContainSingle().Which.Username.Should().Be("erin");

        var blobcat = reactions[1];
        blobcat.Count.Should().Be(2);
        blobcat.Me.Should().BeFalse();
        blobcat.Url.Should().Be("https://pleroma.example.com/emoji/blobcat.png");
        blobcat.StaticUrl.Should().BeNull();
        blobcat.Accounts.Select(account => account.Acct).Should().Equal("alice@example.com", "bob@example.org");
    }

    [Theory]
    [InlineData(":blobcat:", "blobcat")]
    [InlineData("blobcat", "blobcat")]
    [InlineData("☕️", "☕")]
    [InlineData("☕", "☕")]
    public async Task Get_WithAnEmoji_KeepsOnlyItsReaction_WhateverItsForm(string emoji, string name) {
        handler.On(HttpMethod.Get, BaseUri + "/api/v1/pleroma/statuses/S1/reactions").WithFixture("pleroma/reactions-by.json");

        var reactions = await CreateClientFor("akkoma").Reactions.GetAsync(StatusId, emoji);

        reactions.Should().ContainSingle().Which.Name.Should().Be(name);
    }

    [Fact]
    public async Task Get_OnFedibird_ReadsTheStatus_AndEveryPageOfWhoReacted_AndJoinsThem() {
        const string statusUri = BaseUri + "/api/v1/statuses/S1";
        const string accountsUri = statusUri + "/emoji_reactioned_by";
        handler.On(HttpMethod.Get, statusUri).WithFixture("fedibird/status-reactions.json");
        handler.On(HttpMethod.Get, accountsUri + "?limit=80")
            .WithFixture("fedibird/emoji-reactioned-by.json")
            .WithHeader("Link", $"<{accountsUri}?max_id=7002&limit=80>; rel=\"next\"");
        handler.On(HttpMethod.Get, accountsUri + "?max_id=7002&limit=80")
            .WithBody("""[{"id": "110000000000000003", "username": "bob", "acct": "bob@example.com"}]""");

        var reactions = await CreateClientFor("fedibird").Reactions.GetAsync(StatusId);

        handler.Requests.Select(request => request.Uri.AbsoluteUri).Should().Equal(
            statusUri, accountsUri + "?limit=80", accountsUri + "?max_id=7002&limit=80");
        reactions.Select(reaction => reaction.Name).Should().Equal("👍🏽", "blobcat", "blobfox@example.org");
        reactions[0].Me.Should().BeTrue();
        reactions[0].Count.Should().Be(2);
        reactions[0].Accounts.Select(account => account.Username).Should().Equal("jun", "alice");
        reactions[1].Url.Should().Be("https://fedibird.example.com/emoji/blobcat.png");
        reactions[1].StaticUrl.Should().Be("https://fedibird.example.com/emoji/blobcat-static.png");
        reactions[1].Accounts.Should().ContainSingle().Which.Acct.Should().Be("bob@example.com");
        reactions[2].Accounts.Should().ContainSingle().Which.Username.Should().Be("alice");
    }

    [Fact]
    public async Task Get_OnFedibird_StopsPaging_OnceItHasEveryAccountTheEmojiNeeds() {
        const string statusUri = BaseUri + "/api/v1/statuses/S1";
        const string accountsUri = statusUri + "/emoji_reactioned_by";
        handler.On(HttpMethod.Get, statusUri).WithFixture("fedibird/status-reactions.json");
        handler.On(HttpMethod.Get, accountsUri + "?limit=80")
            .WithFixture("fedibird/emoji-reactioned-by.json")
            .WithHeader("Link", $"<{accountsUri}?max_id=7002&limit=80>; rel=\"next\"");

        var reactions = await CreateClientFor("fedibird").Reactions.GetAsync(StatusId, "blobfox@example.org");

        handler.Requests.Should().HaveCount(2);
        reactions.Should().ContainSingle().Which.Accounts.Should().ContainSingle().Which.Username.Should().Be("alice");
    }

    [Fact]
    public async Task Get_OnFedibird_ForAnEmojiNobodyUsed_ReadsOnlyTheStatus() {
        handler.On(HttpMethod.Get, BaseUri + "/api/v1/statuses/S1").WithFixture("fedibird/status-reactions.json");

        var reactions = await CreateClientFor("fedibird").Reactions.GetAsync(StatusId, "🎉");

        reactions.Should().BeEmpty();
        handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Get_OnIceshrimpNet_ReadsTheStatus_AndGroupsWhoReactedByEmoji() {
        const string statusUri = BaseUri + "/api/v1/statuses/S1";
        handler.On(HttpMethod.Get, statusUri).WithFixture("iceshrimp/status-reactions.json");
        handler.On(HttpMethod.Get, statusUri + "/reactions?limit=60").WithFixture("iceshrimp/reactions.json");

        var reactions = await CreateClientFor("Iceshrimp.NET").Reactions.GetAsync(StatusId);

        handler.Requests.Select(request => request.Uri.AbsoluteUri)
            .Should().Equal(statusUri, statusUri + "/reactions?limit=60");
        reactions.Select(reaction => reaction.Name).Should().Equal("👍", "blobcat");
        reactions[0].Count.Should().Be(2);
        reactions[0].Accounts.Select(account => account.Username).Should().Equal("alice", "carol");
        reactions[1].Me.Should().BeTrue();
        reactions[1].Url.Should().Be("https://shrimp.example.net/files/blobcat.png");
        reactions[1].Accounts.Should().ContainSingle().Which.Username.Should().Be("bob");
    }

    public static TheoryData<string, string[], int[]> StatusFixtures => new() {
        { "akkoma/status-reactions.json", ["🍅", "blobcat", "blobfox@example.org"], [2, 1, 1] },
        { "pleroma/status-reactions-custom.json", ["☕", "blobcat"], [1, 2] },
        { "fedibird/status-reactions.json", ["👍🏽", "blobcat", "blobfox@example.org"], [2, 1, 1] },
        { "iceshrimp/status-reactions.json", ["👍", "blobcat"], [2, 1] },
        { "sharkey/status-reactions.json", ["❤", "blobcat", "blobfox@example.org"], [1, 2, 1] },
        { "mitra/status-reactions.json", ["🎉"], [3] },
    };

    [Theory]
    [MemberData(nameof(StatusFixtures))]
    public void AStatus_ReadsItsReactions_IntoOneList_OnEveryServer(string fixture, string[] names, int[] counts) {
        var status = ReadStatus(Fixture.Read(fixture));

        status.EmojiReactions.Select(reaction => reaction.Name).Should().Equal(names);
        status.EmojiReactions.Select(reaction => reaction.Count).Should().Equal(counts);
    }

    [Fact]
    public void AnAkkomaStatus_ReadsItsCustomAndRemoteEmoji_WithTheirAccountIds() {
        var reactions = ReadStatus(Fixture.Read("akkoma/status-reactions.json")).EmojiReactions;

        reactions[0].Me.Should().BeTrue();
        reactions[0].Url.Should().BeNull();
        reactions[0].AccountIds.Should().Equal("AdXF7a1b2c3d4e5f6g", "AdXFAbCdEfGhIjKl01");
        reactions[1].Url.Should().Be("https://akko.example.org/emoji/blobcat.png");
        reactions[2].AccountIds.Should().Equal("AdXFAbCdEfGhIjKl03");
    }

    [Fact]
    public void AFedibirdStatus_PutsARemoteEmojisServer_InItsName() {
        var reactions = ReadStatus(Fixture.Read("fedibird/status-reactions.json")).EmojiReactions;

        reactions[1].Domain.Should().BeNull();
        reactions[2].Name.Should().Be("blobfox@example.org");
        reactions[2].Domain.Should().Be("example.org");
        reactions[2].StaticUrl.Should().Be("https://fedibird.example.com/emoji/remote/blobfox-static.png");
        reactions[2].AccountIds.Should().Equal("110000000000000002");
    }

    [Fact]
    public void APleromaStatus_WithoutAccountIds_ReadsThemAsEmpty() {
        var reactions = ReadStatus(Fixture.Read("pleroma/status-reactions-custom.json")).EmojiReactions;

        reactions.Should().AllSatisfy(reaction => reaction.AccountIds.Should().BeEmpty());
        reactions[1].Url.Should().Be("https://pleroma.example.com/emoji/blobcat.png");
    }

    [Theory]
    [InlineData("mastodon/status.json")]
    [InlineData("gotosocial/status.json")]
    public void AStatusWithoutReactions_HasAnEmptyList(string fixture) =>
        ReadStatus(Fixture.Read(fixture)).EmojiReactions.Should().BeEmpty();

    [Fact]
    public void ShortcodesInColons_AndALocalEmojisAtDot_ReadBare() {
        var status = ReadStatus(
            """
            {
              "id": "1",
              "reactions": [
                {"name": ":blobcat:", "count": 1, "me": false},
                {"name": ":blobfox@.:", "count": 1, "me": false},
                {"name": ":blobowl@example.org:", "count": 1, "me": false}
              ]
            }
            """);

        status.EmojiReactions.Select(reaction => reaction.Name).Should().Equal("blobcat", "blobfox", "blobowl@example.org");
    }

    [Fact]
    public void AnEmptyTopLevelList_GivesWayToThePleromaObjects() {
        var status = ReadStatus(
            """
            {
              "id": "1",
              "emoji_reactions": [],
              "pleroma": {"emoji_reactions": [{"name": "🌱", "count": 4, "me": true}]}
            }
            """);

        status.EmojiReactions.Should().ContainSingle().Which.Should().BeEquivalentTo(new EmojiReaction { Name = "🌱", Count = 4, Me = true });
    }

    [Fact]
    public void AStatus_WritesItsPleromaObjectBack_WithEveryMember() {
        var status = ReadStatus(Fixture.Read("akkoma/status-reactions.json"));

        var json = JsonSerializer.Serialize(status, MastodonJsonContext.Default.Status);

        using var document = JsonDocument.Parse(json);
        var pleroma = document.RootElement.GetProperty("pleroma");
        pleroma.GetProperty("conversation_id").GetInt32().Should().Be(1240);
        pleroma.GetProperty("thread_muted").GetBoolean().Should().BeFalse();
        pleroma.GetProperty("emoji_reactions").GetArrayLength().Should().Be(3);
        document.RootElement.GetProperty("emoji_reactions").GetArrayLength().Should().Be(3);
        document.RootElement.TryGetProperty("reactions", out _).Should().BeFalse();
    }

    [Fact]
    public void AMastodonStatus_IsWrittenWithoutTheOtherServersFields() {
        var json = JsonSerializer.Serialize(
            ReadStatus(Fixture.Read("mastodon/status.json")), MastodonJsonContext.Default.Status);

        using var document = JsonDocument.Parse(json);
        document.RootElement.TryGetProperty("pleroma", out _).Should().BeFalse();
        document.RootElement.TryGetProperty("reactions", out _).Should().BeFalse();
        document.RootElement.TryGetProperty("emoji_reactions", out _).Should().BeFalse();
    }

    private MastodonClient CreateClientFor(string software) =>
        handler.CreateMastodonClient(options: new MastodonClientOptions {
            Server = new ServerInfo {
                Software = ServerSoftware.FromName(software),
                SoftwareName = software,
                ApiBaseUri = new Uri(BaseUri + "/"),
            },
        });

    private static Status ReadStatus(string json) => JsonSerializer.Deserialize(json, MastodonJsonContext.Default.Status)!;
}
