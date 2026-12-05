using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests;

public class PagingTests {
    private const string Base = "https://social.example.com/api/v1/timelines/home";

    [Fact]
    public void ALinkHeaderWithBothRelations_GivesNextAndPrevious() {
        var (next, previous) = LinkHeader.Parse(
            $"<{Base}?max_id=109382>; rel=\"next\", <{Base}?min_id=109400>; rel=\"prev\"");

        next.Should().Be(Paging.Older("109382"));
        previous.Should().Be(Paging.Newer("109400"));
    }

    [Fact]
    public void ALinkHeaderWithOneRelation_GivesOnlyThatOne() {
        var (next, previous) = LinkHeader.Parse($"<{Base}?max_id=109382&limit=40>; rel=\"next\"");

        next.Should().Be(new Paging(MaxId: "109382", Limit: 40));
        previous.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<https://social.example.com/about>; rel=\"terms-of-service\"")]
    public void ALinkHeaderWithNoPagingRelation_GivesNeither(string? header) =>
        LinkHeader.Parse(header).Should().Be(((Paging?)null, (Paging?)null));

    [Fact]
    public void ALinkWithoutAnId_IsNoPage() =>
        LinkHeader.Parse($"<{Base}?local=true>; rel=\"next\"").Next.Should().BeNull();

    [Fact]
    public void ExtraParameters_AndCommasInQuotedValues_AreSkipped() {
        var (next, previous) = LinkHeader.Parse(
            $"<{Base}?max_id=7&only_media=true>; title=\"older, please\"; rel=\"next\"; type=\"application/json\", "
            + $"<{Base}?since_id=9&exclude_types[]=follow>; rel=prev");

        next.Should().Be(Paging.Older("7"));
        previous.Should().Be(new Paging(SinceId: "9"));
    }

    [Fact]
    public void OpaqueIds_AreKeptAsTheyCame() {
        // Favorites, bookmarks, blocks, mutes and follow requests page by IDs of their own.
        var (next, previous) = LinkHeader.Parse(
            "<https://social.example.com/api/v1/bookmarks?max_id=01HQ3Z8XK%2BABC>; rel=\"next\", "
            + "<https://social.example.com/api/v1/bookmarks?min_id=01HQ3Z9QT2>; rel=\"prev\"");

        next!.MaxId.Should().Be("01HQ3Z8XK+ABC");
        previous!.MinId.Should().Be("01HQ3Z9QT2");
    }

    [Fact]
    public void RelationNames_AreCaseInsensitive_AndMayBeSeveral() {
        var (next, previous) = LinkHeader.Parse(
            $"<{Base}?max_id=5>; REL=\"Next\", <{Base}?min_id=6>; rel=\"prev previous\"");

        next.Should().Be(Paging.Older("5"));
        previous.Should().Be(Paging.Newer("6"));
    }

    [Fact]
    public async Task APage_ReadsItsItemsAndItsLinkHeader() {
        var handler = new FakeHttpHandler();
        handler.On(HttpMethod.Get, Base)
            .WithFixture("mastodon/timeline-home.json")
            .WithHeader("Link", $"<{Base}?max_id=100>; rel=\"next\", <{Base}?min_id=200>; rel=\"prev\"");
        var client = handler.CreateMastodonClient();

        var page = await client.Http.GetPageAsync(
            "/api/v1/timelines/home", query: null, Paging.Older("300", limit: 2),
            MastodonJsonContext.Default.IReadOnlyListStatus, CancellationToken.None);

        page.Items.Select(item => item.Id).Should().Equal("113597900000000001", "113597841203456789");
        page.Next.Should().Be(Paging.Older("100"));
        page.Previous.Should().Be(Paging.Newer("200"));
        handler.Requests.Single().Uri.Query.Should().Be("?max_id=300&limit=2");
    }

    [Fact]
    public async Task APageWithoutALinkHeader_HasNoNeighbors() {
        var handler = new FakeHttpHandler();
        handler.On(HttpMethod.Get, Base).WithBody("[]");
        var client = handler.CreateMastodonClient();

        var page = await client.Http.GetPageAsync(
            "/api/v1/timelines/home", query: null, paging: null, MastodonJsonContext.Default.IReadOnlyListStatus,
            CancellationToken.None);

        page.Should().BeEquivalentTo(new Page<Status>([], null, null));
    }

    [Fact]
    public void TheFactories_SetWhatTheySay() {
        Paging.Latest().Should().Be(new Paging());
        Paging.Latest(40).Should().Be(new Paging(Limit: 40));
        Paging.Older("1", 20).Should().Be(new Paging(MaxId: "1", Limit: 20));
        Paging.Newer("2").Should().Be(new Paging(MinId: "2"));
    }

    [Fact]
    public void ThePaging_IsWrittenToTheQuery() {
        var query = new QueryBuilder();

        new Paging("1", "2", "3", 40).AddTo(query);

        query.ToString().Should().Be("max_id=1&min_id=2&since_id=3&limit=40");
    }

    [Fact]
    public void AnEmptyId_IsRefused() {
        var older = () => Paging.Older("");
        var newer = () => Paging.Newer("");

        older.Should().Throw<ArgumentException>();
        newer.Should().Throw<ArgumentException>();
    }
}
