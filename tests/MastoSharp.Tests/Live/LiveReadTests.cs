using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// The live suite's read tests, as <c>alice</c> (or the account of <c>MASTOSHARP_LIVE_TOKEN</c>):
/// safe against a real test account. Where a read needs a post to exist, it makes one only with
/// <c>MASTOSHARP_LIVE_WRITE=1</c>, and deletes it afterwards.
/// </summary>
[Collection(LiveCollection.Name)]
[Trait("Category", LiveServer.Category)]
public class LiveReadTests {
    [SkippableFact]
    public async Task Detection_NamesTheServer_AndItsApiBaseUri() {
        LiveServer.RequireServer();
        var address = LiveServer.Address!;

        var server = await new ServerDetector(LiveServer.ClientOptions).DetectAsync(address.ToString());

        server.ApiBaseUri.Should().Be(new Uri(address, "/"));
        server.Software.Should().NotBe(ServerSoftware.Unidentified);

        if (Same(address, "MASTOSHARP_LIVE_GOTOSOCIAL")) {
            server.Software.Should().Be(ServerSoftware.GoToSocial);
            server.Version.Should().NotBeNull();
        } else if (Same(address, "MASTOSHARP_LIVE_MASTODON")) {
            server.Software.Should().Be(ServerSoftware.Mastodon);
            server.MastodonApiVersion.Should().NotBeNull();
        }
    }

    [SkippableFact]
    public async Task TheInstance_IsRead() {
        var client = await LiveServer.GetAliceAsync();

        var instance = await client.Instance.GetAsync();

        instance.Domain.Should().NotBeNullOrEmpty();
        instance.Version.Should().NotBeNullOrEmpty();
    }

    [SkippableFact]
    public async Task VerifyCredentials_ReadsTheAccount() {
        var client = await LiveServer.GetAliceAsync();

        var account = await client.Accounts.VerifyCredentialsAsync();

        account.Id.Should().NotBeNullOrEmpty();
        account.Username.Should().NotBeNullOrEmpty();

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MASTOSHARP_LIVE_TOKEN"))) {
            account.Username.Should().Be("alice");
        }
    }

    [SkippableFact]
    public async Task EachTimeline_ReadsItsFirstPage_AndItsNextPage() {
        var client = await LiveServer.GetAliceAsync();

        // What the home, public and local timelines hold depends on the tests before this one and on
        // when the server's background jobs fill its feeds (Mastodon's Sidekiq fills the home feed),
        // so for them the test asserts only that both pages read. The proof that Next pages is a
        // hashtag no other post has carried: where writing is allowed, three public posts (GoToSocial's
        // default is unlisted) with a tag made for this run fill its timeline at two posts a page.
        // Without writing, the shared tag may be one GoToSocial has never seen, and answers 404 for.
        var tag = LiveServer.CanWrite ? $"mastosharp{Guid.NewGuid():N}"[..18] : "mastosharp";
        List<Status> posted = [];

        try {
            if (LiveServer.CanWrite) {
                for (var i = 1; i <= 3; i++) {
                    posted.Add(await client.Statuses.PostAsync(
                        new PostStatusParameters {
                            Text = $"Live test post {i}. #{tag}",
                            Visibility = StatusVisibility.Public,
                        }));
                }
            }

            await ReadTwoPagesAsync(paging => client.Timelines.GetHomeAsync(paging: paging));
            await ReadTwoPagesAsync(paging => client.Timelines.GetPublicAsync(paging: paging));
            await ReadTwoPagesAsync(
                paging => client.Timelines.GetPublicAsync(new PublicTimelineParameters { Local = true }, paging));

            if (posted.Count > 0) {
                await ReadTheTagsTwoPagesAsync(client, tag, posted);
            } else {
                try {
                    await ReadTwoPagesAsync(paging => client.Timelines.GetHashtagAsync(tag, paging: paging));
                } catch (MastodonNotFoundException) {
                    // The server has never seen the tag.
                }
            }

            await ReadTwoPagesAsync(paging => client.Timelines.GetFavoritesAsync(paging));

            if (await LiveServer.MaySupportAsync(client, ServerFeature.Bookmarks)) {
                await ReadTwoPagesAsync(paging => client.Timelines.GetBookmarksAsync(paging));
            }

            foreach (var list in await client.Lists.GetAllAsync()) {
                await ReadTwoPagesAsync(paging => client.Timelines.GetListAsync(list.Id, paging));
            }
        } finally {
            foreach (var status in posted) {
                await client.Statuses.DeleteAsync(status.Id);
            }
        }
    }

    [SkippableFact]
    public async Task AThread_IsRead() {
        var client = await LiveServer.GetAliceAsync();

        if (!LiveServer.CanWrite) {
            var newest = (await client.Timelines.GetPublicAsync(paging: new Paging(Limit: 1))).Items;
            Skip.If(newest.Count == 0, "No public post to read a thread from, and MASTOSHARP_LIVE_WRITE is not 1.");

            await client.Statuses.GetContextAsync(newest[0].Id);

            return;
        }

        var root = await client.Statuses.PostAsync(new PostStatusParameters { Text = "A thread's first post." });

        try {
            var reply = await client.Statuses.PostAsync(
                new PostStatusParameters { Text = "Its reply.", InReplyToId = root.Id });

            try {
                var context = await client.Statuses.GetContextAsync(reply.Id);

                context.Ancestors.Select(status => status.Id).Should().Contain(root.Id);
                (await client.Statuses.GetContextAsync(root.Id)).Descendants.Select(status => status.Id)
                    .Should().Contain(reply.Id);
            } finally {
                await client.Statuses.DeleteAsync(reply.Id);
            }
        } finally {
            await client.Statuses.DeleteAsync(root.Id);
        }
    }

    [SkippableFact]
    public async Task Notifications_AreRead_PlainAndGroupedWhereSupported() {
        var client = await LiveServer.GetAliceAsync();

        await ReadTwoPagesAsync(paging => client.Notifications.GetAsync(paging: paging));

        if (ServerFeatures.IsSupported(await client.GetServerAsync(), ServerFeature.GroupedNotifications)) {
            var grouped = await client.GroupedNotifications.GetAsync();

            if (grouped.Next is { } next) {
                await client.GroupedNotifications.GetAsync(paging: next);
            }
        }
    }

    [SkippableFact]
    public async Task Markers_AreRead() {
        var client = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(client, ServerFeature.Markers);

        await client.Markers.GetAsync();
    }

    [SkippableFact]
    public async Task ListsAndFilters_AreRead() {
        var client = await LiveServer.GetAliceAsync();

        await client.Lists.GetAllAsync();
        await client.Filters.GetAllAsync();
    }

    [SkippableFact]
    public async Task Search_FindsTheAccount() {
        var client = await LiveServer.GetAliceAsync();
        var me = await client.Accounts.VerifyCredentialsAsync();

        var results = await client.Search.SearchAsync(
            me.Username, new SearchParameters { Type = SearchType.Accounts });

        results.Accounts.Select(account => account.Id).Should().Contain(me.Id);
    }

    [SkippableFact]
    public async Task Trends_AreRead() {
        var client = await LiveServer.GetAliceAsync();

        await client.Trends.GetTagsAsync();

        if (await LiveServer.MaySupportAsync(client, ServerFeature.TrendingStatusesAndLinks)) {
            await client.Trends.GetStatusesAsync();
            await client.Trends.GetLinksAsync();
        }
    }

    [SkippableFact]
    public async Task Collections_AreRead() {
        var client = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(client, ServerFeature.Collections);
        var me = await client.Accounts.VerifyCredentialsAsync();

        await client.Collections.GetForAccountAsync(me.Id);
    }

    [SkippableFact]
    public async Task Announcements_AreRead() {
        var client = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(client, ServerFeature.Announcements);

        await client.Announcements.GetAsync();
    }

    // Reads a page of two and the page Next links to, where there is one.
    private static async Task ReadTwoPagesAsync<T>(Func<Paging?, Task<Page<T>>> read) {
        var first = await read(new Paging(Limit: 2));

        if (first.Next is { } next) {
            await read(next);
        }
    }

    // Reads the timeline of a tag only the three posts carry, at two a page: the first page is the
    // two newest, and the page its Next links to starts with the oldest. A server may index a post's
    // tags after answering the post, so this waits up to ten seconds for all three to show.
    private static async Task ReadTheTagsTwoPagesAsync(MastodonClient client, string tag, List<Status> posted) {
        var newestFirst = posted.Select(status => status.Id).Reverse().ToList();

        for (var attempt = 1; attempt < 10; attempt++) {
            var all = await client.Timelines.GetHashtagAsync(tag, paging: new Paging(Limit: 3));

            if (all.Items.Count == newestFirst.Count) {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        var first = await client.Timelines.GetHashtagAsync(tag, paging: new Paging(Limit: 2));

        first.Items.Select(status => status.Id).Should().Equal(newestFirst[0], newestFirst[1]);
        first.Next.Should().NotBeNull("a full page links to the next");

        var second = await client.Timelines.GetHashtagAsync(tag, paging: first.Next);

        second.Items.Select(status => status.Id).Should().Equal(newestFirst[2]);
    }

    private static bool Same(Uri address, string variable) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value
        && Uri.Compare(new Uri(value), address, UriComponents.SchemeAndServer, UriFormat.Unescaped,
            StringComparison.OrdinalIgnoreCase) == 0;
}
