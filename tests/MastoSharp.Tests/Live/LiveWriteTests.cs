using System.Net;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// The live suite's write tests, as <c>alice</c> with <c>bob</c> as the other party. They run only
/// with <c>MASTOSHARP_LIVE_WRITE=1</c>, which nobody sets against a real account with followers,
/// and each deletes what it made, in a <c>finally</c>.
/// </summary>
[Collection(LiveCollection.Name)]
[Trait("Category", LiveServer.Category)]
public class LiveWriteTests {
    // A 1×1 PNG, for the media upload.
    private static readonly byte[] Pixel = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==");

    [SkippableFact]
    public async Task APost_IsPosted_Edited_AndDeleted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();

        var posted = await alice.Statuses.PostAsync(new PostStatusParameters { Text = "A live test post." });

        try {
            posted.Content.Should().Contain("A live test post.");

            if (await LiveServer.MaySupportAsync(alice, ServerFeature.Edit)) {
                var edited = await alice.Statuses.EditAsync(
                    posted.Id, new EditStatusParameters { Text = "An edited live test post." });

                edited.Content.Should().Contain("An edited live test post.");
                edited.EditedAt.Should().NotBeNull();
            }
        } finally {
            await alice.Statuses.DeleteAsync(posted.Id);
        }

        // Mastodon answers 404 for a deleted post; GoToSocial answers 410 (Gone).
        await FluentActions.Awaiting(() => alice.Statuses.GetAsync(posted.Id))
            .Should().ThrowAsync<MastodonApiException>()
            .Where(exception => exception.StatusCode == HttpStatusCode.NotFound
                || exception.StatusCode == HttpStatusCode.Gone);
    }

    [SkippableFact]
    public async Task AReply_WithAContentWarning_IsPosted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        var root = await alice.Statuses.PostAsync(new PostStatusParameters { Text = "A post to reply to." });

        try {
            var reply = await alice.Statuses.PostAsync(new PostStatusParameters {
                Text = "A reply behind a warning.",
                SpoilerText = "A content warning",
                InReplyToId = root.Id,
            });

            try {
                reply.InReplyToId.Should().Be(root.Id);
                reply.SpoilerText.Should().Be("A content warning");
            } finally {
                await alice.Statuses.DeleteAsync(reply.Id);
            }
        } finally {
            await alice.Statuses.DeleteAsync(root.Id);
        }
    }

    [SkippableFact]
    public async Task AMarkdownPost_IsPosted_WhereTheServerListsMarkdown() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        var server = await alice.GetServerAsync();
        Skip.IfNot(
            server.PostFormats.Contains(StatusContentType.Markdown),
            $"{server.SoftwareName} does not list Markdown among its post formats.");

        var posted = await alice.Statuses.PostAsync(new PostStatusParameters {
            Text = "Some **bold** words.",
            ContentType = StatusContentType.Markdown,
        });

        try {
            posted.Content.Should().Contain("<strong>bold</strong>");
        } finally {
            await alice.Statuses.DeleteAsync(posted.Id);
        }
    }

    [SkippableFact]
    public async Task APoll_IsPosted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.Polls);

        var posted = await alice.Statuses.PostAsync(new PostStatusParameters {
            Text = "A live test poll.",
            Poll = new PollParameters { Options = ["Yes", "No"], ExpiresIn = TimeSpan.FromHours(1) },
        });

        try {
            posted.Poll.Should().NotBeNull();
            posted.Poll!.Options.Select(option => option.Title).Should().Equal("Yes", "No");
        } finally {
            await alice.Statuses.DeleteAsync(posted.Id);
        }
    }

    [SkippableFact]
    public async Task AMediaUpload_WithADescription_IsPosted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        using var content = new MemoryStream(Pixel);

        var media = await alice.Media.UploadAsync(new MediaUpload {
            Content = content,
            FileName = "pixel.png",
            ContentType = "image/png",
            Description = "A single red pixel.",
        });

        media.Description.Should().Be("A single red pixel.");
        var posted = await alice.Statuses.PostAsync(
            new PostStatusParameters { Text = "A live test picture.", MediaIds = [media.Id] });

        try {
            posted.MediaAttachments.Should().ContainSingle().Which.Description.Should().Be("A single red pixel.");
        } finally {
            await alice.Statuses.DeleteAsync(posted.Id);
        }
    }

    [SkippableFact]
    public async Task FavoriteBookmarkAndBoost_AreDoneAndUndone() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        var bob = await LiveServer.GetBobAsync();
        var post = await bob.Statuses.PostAsync(new PostStatusParameters { Text = "A post of bob's to act on." });

        try {
            (await alice.Statuses.FavoriteAsync(post.Id)).Favorited.Should().BeTrue();
            (await alice.Statuses.UnfavoriteAsync(post.Id)).Favorited.Should().BeFalse();

            (await alice.Statuses.BookmarkAsync(post.Id)).Bookmarked.Should().BeTrue();
            (await alice.Statuses.UnbookmarkAsync(post.Id)).Bookmarked.Should().BeFalse();

            var boost = await alice.Statuses.ReblogAsync(post.Id);
            boost.Reblog.Should().NotBeNull();
            boost.Reblog!.Id.Should().Be(post.Id);
            (await alice.Statuses.UnreblogAsync(post.Id)).Reblogged.Should().BeFalse();
        } finally {
            await bob.Statuses.DeleteAsync(post.Id);
        }
    }

    [SkippableFact]
    public async Task AQuote_OfBobsPost_IsPosted_WhereSupported() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.QuotesWrite);
        var bob = await LiveServer.GetBobAsync();
        var post = await bob.Statuses.PostAsync(new PostStatusParameters {
            Text = "A post of bob's to quote.",
            QuoteApprovalPolicy = QuoteApprovalPolicy.Public,
        });

        try {
            var quote = await alice.Statuses.PostAsync(
                new PostStatusParameters { Text = "Quoting bob.", QuotedStatusId = post.Id });

            try {
                quote.Quote.Should().NotBeNull();
                (quote.Quote!.QuotedStatus?.Id ?? quote.Quote.QuotedStatusId).Should().Be(post.Id);
            } finally {
                await alice.Statuses.DeleteAsync(quote.Id);
            }
        } finally {
            await bob.Statuses.DeleteAsync(post.Id);
        }
    }

    [SkippableFact]
    public async Task AList_IsCreated_GivenAMember_AndDeleted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        var bob = await LiveServer.GetBobAsync();
        var bobId = (await bob.Accounts.VerifyCredentialsAsync()).Id;

        // A list holds only accounts the user follows.
        await FollowAsync(alice, bob, bobId);

        try {
            var list = await alice.Lists.CreateAsync(new ListParameters { Title = "Live test list" });

            try {
                await alice.Lists.AddAccountsAsync(list.Id, [bobId]);

                (await alice.Lists.GetAccountsAsync(list.Id)).Items.Select(account => account.Id)
                    .Should().Contain(bobId);
            } finally {
                await alice.Lists.DeleteAsync(list.Id);
            }
        } finally {
            await alice.Accounts.UnfollowAsync(bobId);
        }
    }

    [SkippableFact]
    public async Task AFilter_IsCreated_AndDeleted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();

        var filter = await alice.Filters.CreateAsync(new FilterParameters {
            Title = "Live test filter",
            Context = [FilterContext.Home],
            Action = FilterAction.Warn,
            Keywords = [new FilterKeywordParameters { Keyword = "mastosharp-live" }],
        });

        try {
            (await alice.Filters.GetAsync(filter.Id)).Title.Should().Be("Live test filter");
        } finally {
            await alice.Filters.DeleteAsync(filter.Id);
        }
    }

    [SkippableFact]
    public async Task ACollection_WithBob_IsCreated_AndDeleted() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.Collections);
        var bob = await LiveServer.GetBobAsync();
        var bobAccount = await bob.Accounts.VerifyCredentialsAsync();
        var bobId = bobAccount.Id;

        // A local account can be featured only when it is discoverable, which a new one is not.
        await bob.Accounts.UpdateCredentialsAsync(new UpdateCredentialsParameters { Discoverable = true });

        // Mastodon 5.0 refuses a new collection without sensitive and discoverable (422, "is not
        // included in the list"), so CreateAsync requires both.
        var collection = await alice.Collections.CreateAsync(new CollectionParameters {
            Name = "Live test",
            Description = "A collection the live suite makes.",
            Sensitive = false,
            Discoverable = false,
        });

        try {
            var item = await alice.Collections.AddAccountAsync(collection.Id, bobId);

            item.Id.Should().NotBeNullOrEmpty();
            (await alice.Collections.GetAsync(collection.Id)).Accounts.Select(account => account.Id)
                .Should().Contain(bobId);
        } finally {
            await alice.Collections.DeleteAsync(collection.Id);
            await bob.Accounts.UpdateCredentialsAsync(
                new UpdateCredentialsParameters { Discoverable = bobAccount.Discoverable ?? false });
        }
    }

    [SkippableFact]
    public async Task FollowingBob_IsDoneAndUndone() {
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        var bob = await LiveServer.GetBobAsync();
        var bobId = (await bob.Accounts.VerifyCredentialsAsync()).Id;

        try {
            await FollowAsync(alice, bob, bobId);

            (await alice.Accounts.GetRelationshipsAsync([bobId])).Should().ContainSingle()
                .Which.Following.Should().BeTrue();
        } finally {
            (await alice.Accounts.UnfollowAsync(bobId)).Following.Should().BeFalse();
        }
    }

    // Follows bob, and has bob accept the request where his account asks for one.
    private static async Task FollowAsync(MastodonClient alice, MastodonClient bob, string bobId) {
        var relationship = await alice.Accounts.FollowAsync(bobId);

        if (relationship.Requested && !relationship.Following) {
            var aliceId = (await alice.Accounts.VerifyCredentialsAsync()).Id;
            await bob.FollowRequests.AuthorizeAsync(aliceId);
        }
    }
}
