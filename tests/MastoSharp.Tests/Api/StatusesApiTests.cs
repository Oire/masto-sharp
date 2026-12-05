using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class StatusesApiTests {
    private const string Base = "https://social.example.com";
    private const string StatusesUri = Base + "/api/v1/statuses";
    private const string StatusId = "113597940000000001";
    private const string StatusUri = StatusesUri + "/" + StatusId;

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_SendsItsPath_AndReadsTheStatus() {
        handler.On(HttpMethod.Get, StatusUri).WithFixture("mastodon/status-posted.json");

        var status = await handler.CreateMastodonClient().Statuses.GetAsync(StatusId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(StatusUri);
        request.Header("Authorization").Should().Be("Bearer token");

        status.Id.Should().Be("113598100000000001");
        status.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 30, 0, TimeSpan.Zero));
        status.Account.Acct.Should().Be("alice");
        status.InReplyToId.Should().Be(StatusId);
        status.InReplyToAccountId.Should().Be("109302436954721990");
        status.Sensitive.Should().BeTrue();
        status.SpoilerText.Should().Be("Rail delays");
        status.Visibility.Should().Be(StatusVisibility.Unlisted);
        status.Language.Should().Be("en");
        status.Application!.Name.Should().Be("MastoSharp sample");
        status.Mentions.Should().ContainSingle().Which.Acct.Should().Be("bob@example.org");
        status.QuoteApproval!.Automatic.Should().Equal(ApprovalAudience.Followers);
        status.Favorited.Should().BeFalse();
        status.Reblogged.Should().BeFalse();
        status.Bookmarked.Should().BeFalse();
        status.Pinned.Should().BeFalse();
    }

    [Fact]
    public async Task GetMany_SendsTheIdsAsAnArray() {
        handler.On(HttpMethod.Get, StatusesUri).WithFixture("mastodon/timeline-public.json");

        var statuses = await handler.CreateMastodonClient().Statuses
            .GetManyAsync(["113597950000000002", "113597940000000001"]);

        handler.Requests.Single().Uri.Query.Should().Be("?id[]=113597950000000002&id[]=113597940000000001");
        statuses.Select(status => status.Id).Should().Equal("113597950000000002", "113597940000000001");
    }

    [Fact]
    public async Task GetMany_WithNoIds_SendsNothing() {
        var statuses = await handler.CreateMastodonClient().Statuses.GetManyAsync([]);

        statuses.Should().BeEmpty();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_APlainPost_SendsOnlyItsText_AsJson() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");

        var status = await handler.CreateMastodonClient().Statuses
            .PostAsync(new PostStatusParameters { Text = "The night train was late again." });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(StatusesUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        AssertJson(request.Body, """{"status":"The night train was late again."}""");
        status.Id.Should().Be("113598100000000001");
    }

    [Fact]
    public async Task Post_AReplyWithAContentWarning_SendsItsFields() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");

        await handler.CreateMastodonClient().Statuses.PostAsync(new PostStatusParameters {
            Text = "@bob@example.org The night train was forty minutes late again.",
            InReplyToId = StatusId,
            Sensitive = true,
            SpoilerText = "Rail delays",
            Visibility = StatusVisibility.Unlisted,
            Language = "en",
        });

        AssertJson(handler.Requests.Single().Body, """
            {
              "status": "@bob@example.org The night train was forty minutes late again.",
              "in_reply_to_id": "113597940000000001",
              "sensitive": true,
              "spoiler_text": "Rail delays",
              "visibility": "unlisted",
              "language": "en"
            }
            """);
    }

    [Fact]
    public async Task Post_APoll_SendsItsOptions_AndItsDurationInSeconds() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-poll.json");

        await handler.CreateMastodonClient().Statuses.PostAsync(new PostStatusParameters {
            Text = "Which tea goes with a long train ride?",
            Poll = new PollParameters {
                Options = ["Assam", "Darjeeling"],
                ExpiresIn = TimeSpan.FromDays(1),
                Multiple = true,
            },
        });

        AssertJson(handler.Requests.Single().Body, """
            {
              "status": "Which tea goes with a long train ride?",
              "poll": { "options": ["Assam", "Darjeeling"], "expires_in": 86400, "multiple": true }
            }
            """);
    }

    [Fact]
    public async Task Post_MediaAlone_SendsTheMediaIds() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-media.json");

        await handler.CreateMastodonClient().Statuses.PostAsync(new PostStatusParameters {
            MediaIds = ["22345792", "22345793"],
            Poll = null,
        });

        AssertJson(handler.Requests.Single().Body, """{"media_ids":["22345792","22345793"]}""");
    }

    [Fact]
    public async Task Post_AQuote_SendsTheQuotedStatus_AndThePolicy() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-quote.json");
        var mastodon = new ServerInfo {
            Software = ServerSoftware.Mastodon,
            SoftwareName = "mastodon",
            ApiBaseUri = new Uri(Base + "/"),
        };

        var client = handler.CreateMastodonClient(options: new MastodonClientOptions { Server = mastodon });

        await client.Statuses.PostAsync(new PostStatusParameters {
            Text = "Worth reading.",
            QuotedStatusId = "113597950000000002",
            QuoteApprovalPolicy = QuoteApprovalPolicy.Followers,
        });

        AssertJson(handler.Requests.Single().Body, """
            {"status":"Worth reading.","quoted_status_id":"113597950000000002","quote_approval_policy":"followers"}
            """);
    }

    [Fact]
    public async Task Post_AQuoteWithoutText_IsSent() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-quote.json");

        var mastodon = new ServerInfo {
            Software = ServerSoftware.Mastodon,
            SoftwareName = "mastodon",
            ApiBaseUri = new Uri(Base + "/"),
        };

        var client = handler.CreateMastodonClient(options: new MastodonClientOptions { Server = mastodon });

        // Mastodon 4.5 posts a quote with no text.
        await client.Statuses.PostAsync(new PostStatusParameters { QuotedStatusId = "113597950000000002" });

        AssertJson(handler.Requests.Single().Body, """{"quoted_status_id":"113597950000000002"}""");
    }

    [Fact]
    public async Task Post_Markdown_SendsTheContentType() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");

        await handler.CreateMastodonClient().Statuses.PostAsync(new PostStatusParameters {
            Text = "**Late** again.",
            ContentType = StatusContentType.Markdown,
        });

        AssertJson(handler.Requests.Single().Body, """{"status":"**Late** again.","content_type":"text/markdown"}""");
    }

    [Fact]
    public async Task Post_WithoutAKey_SendsANewIdempotencyKey_EachCall() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");
        var statuses = handler.CreateMastodonClient().Statuses;
        var parameters = new PostStatusParameters { Text = "Hello" };

        await statuses.PostAsync(parameters);
        await statuses.PostAsync(parameters);

        var keys = handler.Requests.Select(request => request.Header("Idempotency-Key")).ToList();
        keys.Should().AllSatisfy(key => Guid.TryParse(key, out _).Should().BeTrue());
        keys[0].Should().NotBe(keys[1]);
    }

    [Fact]
    public async Task Post_WithAKey_SendsThatKey_EachCall() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/status-posted.json");
        var statuses = handler.CreateMastodonClient().Statuses;
        var parameters = new PostStatusParameters { Text = "Hello", IdempotencyKey = "draft-42" };

        await statuses.PostAsync(parameters);
        await statuses.PostAsync(parameters);

        handler.Requests.Select(request => request.Header("Idempotency-Key")).Should().Equal("draft-42", "draft-42");
        handler.Requests[0].Body.Should().NotContain("draft-42");
    }

    [Fact]
    public async Task Post_WithoutTextMediaOrPoll_IsRefused_BeforeSending() {
        var statuses = handler.CreateMastodonClient().Statuses;

        await statuses.Invoking(api => api.PostAsync(new PostStatusParameters { Text = "  " }))
            .Should().ThrowAsync<ArgumentException>().WithParameterName("parameters");
        await statuses.Invoking(api => api.ScheduleAsync(new PostStatusParameters(), DateTimeOffset.UnixEpoch))
            .Should().ThrowAsync<ArgumentException>().WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_WithMediaAndAPoll_IsRefused_BeforeSending() {
        var parameters = new PostStatusParameters {
            Text = "Both",
            MediaIds = ["22345792"],
            Poll = new PollParameters { Options = ["Yes", "No"], ExpiresIn = TimeSpan.FromHours(1) },
        };

        await handler.CreateMastodonClient().Statuses.Invoking(api => api.PostAsync(parameters))
            .Should().ThrowAsync<ArgumentException>().WithMessage("*both media and a poll*");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_ATextTooLong_IsAValidationException_WithItsDetails() {
        handler.On(HttpMethod.Post, StatusesUri)
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithFixture("mastodon/error-422-status.json");

        var exception = (await handler.CreateMastodonClient().Statuses
            .Invoking(api => api.PostAsync(new PostStatusParameters { Text = new string('a', 501) }))
            .Should().ThrowAsync<MastodonValidationException>()).Which;

        exception.Error.Should().Be("Validation failed: Text character limit of 500 exceeded");
        var detail = exception.Details["text"].Should().ContainSingle().Which;
        detail.Error.Should().Be("ERR_TOO_LONG");
        detail.Description.Should().Be("character limit of 500 exceeded");
    }

    [Fact]
    public async Task Schedule_SendsTheTimeInUtc_AndReadsTheScheduledStatus() {
        handler.On(HttpMethod.Post, StatusesUri).WithFixture("mastodon/scheduled-status.json");
        var at = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(2));

        var scheduled = await handler.CreateMastodonClient().Statuses.ScheduleAsync(
            new PostStatusParameters { Text = "Which tea goes with a long train ride?", IdempotencyKey = "k1" }, at);

        var request = handler.Requests.Single();
        request.Header("Idempotency-Key").Should().Be("k1");
        AssertJson(request.Body, """
            {"status":"Which tea goes with a long train ride?","scheduled_at":"2026-12-05T08:00:00+00:00"}
            """);

        scheduled.Id.Should().Be("3221");
        scheduled.ScheduledAt.Should().Be(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero));
        scheduled.MediaAttachments.Should().BeEmpty();
        var parameters = scheduled.Params;
        parameters.Text.Should().Be("Which tea goes with a long train ride?");
        parameters.Poll!.Options.Should().Equal("Assam", "Darjeeling", "Genmaicha");
        parameters.Poll.ExpiresIn.Should().Be(86400);
        parameters.Poll.Multiple.Should().BeTrue();
        parameters.Poll.HideTotals.Should().BeFalse();
        parameters.MediaIds.Should().BeEmpty();
        parameters.Sensitive.Should().BeNull();
        parameters.SpoilerText.Should().BeNull();
        parameters.Visibility.Should().Be(StatusVisibility.Public);
        parameters.Language.Should().Be("en");
        parameters.Idempotency.Should().Be("0b8e7c52-6a4f-4d0e-9a51-3f2b8a7d6c10");
        // Mastodon sends the reply's ID as the number it stored; it reads as a string.
        parameters.InReplyToId.Should().Be("113597940000000001");
        parameters.QuotedStatusId.Should().Be("113597950000000002");
        parameters.QuoteApprovalPolicy.Should().Be(QuoteApprovalPolicy.Followers);
    }

    [Fact]
    public void AScheduledStatus_FromAClientThatPostedAForm_ReadsItsStringValues() {
        const string json = """
            {
              "id": "3222",
              "scheduled_at": "2026-12-05T08:00:00.000Z",
              "params": {
                "text": "Poll",
                "poll": { "options": ["Yes", "No"], "expires_in": "3600", "multiple": "true", "hide_totals": "0" },
                "sensitive": "false",
                "visibility": null,
                "in_reply_to_id": null,
                "quote_approval_policy": null
              },
              "media_attachments": null
            }
            """;

        var scheduled = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.ScheduledStatus)!;

        scheduled.Params.Poll!.ExpiresIn.Should().Be(3600);
        scheduled.Params.Poll.Multiple.Should().BeTrue();
        scheduled.Params.Poll.HideTotals.Should().BeFalse();
        scheduled.Params.Sensitive.Should().BeFalse();
        scheduled.Params.Visibility.Value.Should().BeNull();
        scheduled.Params.InReplyToId.Should().BeNull();
        scheduled.Params.QuoteApprovalPolicy.Value.Should().BeNull();
        scheduled.MediaAttachments.Should().BeEmpty();
    }

    [Theory]
    [InlineData("reblog")]
    [InlineData("unreblog")]
    [InlineData("favorite")]
    [InlineData("unfavorite")]
    [InlineData("bookmark")]
    [InlineData("unbookmark")]
    public async Task EachAction_PostsToItsPath_AndReturnsTheStatusWithItsFlag(string action) {
        // The favorite paths and JSON name spell the word the British way; WireNames holds them.
        var (segment, flag, value) = action switch {
            "reblog" => ("reblog", "reblogged", true),
            "unreblog" => ("unreblog", "reblogged", false),
            "favorite" => (WireNames.Favorite, WireNames.Favorited, true),
            "unfavorite" => (WireNames.Unfavorite, WireNames.Favorited, false),
            "bookmark" => ("bookmark", "bookmarked", true),
            _ => ("unbookmark", "bookmarked", false),
        };
        var body = JsonNode.Parse(Fixture.Read("mastodon/status-posted.json"))!;
        body[flag] = value;
        handler.On(HttpMethod.Post, $"{StatusUri}/{segment}").WithBody(body.ToJsonString());
        var statuses = handler.CreateMastodonClient().Statuses;

        var status = action switch {
            "reblog" => await statuses.ReblogAsync(StatusId),
            "unreblog" => await statuses.UnreblogAsync(StatusId),
            "favorite" => await statuses.FavoriteAsync(StatusId),
            "unfavorite" => await statuses.UnfavoriteAsync(StatusId),
            "bookmark" => await statuses.BookmarkAsync(StatusId),
            _ => await statuses.UnbookmarkAsync(StatusId),
        };

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be($"{StatusUri}/{segment}");
        request.Body.Should().BeNull();
        var read = flag switch {
            "reblogged" => status.Reblogged,
            "bookmarked" => status.Bookmarked,
            _ => status.Favorited,
        };
        read.Should().Be(value);
    }

    [Fact]
    public async Task Reblog_WithAVisibility_SendsIt() {
        handler.On(HttpMethod.Post, StatusUri + "/reblog").WithFixture("mastodon/status-reblog.json");

        var reblog = await handler.CreateMastodonClient().Statuses.ReblogAsync(StatusId, StatusVisibility.Private);

        AssertJson(handler.Requests.Single().Body, """{"visibility":"private"}""");
        reblog.Reblog.Should().NotBeNull();
    }

    [Fact]
    public async Task Delete_SendsNoParameter_ByDefault_AndReturnsTheSourceText() {
        var body = JsonNode.Parse(Fixture.Read("mastodon/status-posted.json"))!;
        body["text"] = "@bob@example.org The night train was forty minutes late again.";
        handler.On(HttpMethod.Delete, StatusUri).WithBody(body.ToJsonString());

        var deleted = await handler.CreateMastodonClient().Statuses.DeleteAsync(StatusId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(StatusUri);
        deleted.Text.Should().Be("@bob@example.org The night train was forty minutes late again.");
    }

    [Fact]
    public async Task Delete_WithDeleteMedia_SendsIt() {
        handler.On(HttpMethod.Delete, StatusUri).WithFixture("mastodon/status-posted.json");

        await handler.CreateMastodonClient().Statuses.DeleteAsync(StatusId, deleteMedia: true);

        handler.Requests.Single().Uri.Query.Should().Be("?delete_media=true");
    }

    [Fact]
    public async Task GetRebloggedBy_SendsItsPathAndPaging_AndReadsTheAccountsAndTheirNeighbors() {
        const string uri = StatusUri + "/reblogged_by";
        handler.On(HttpMethod.Get, uri)
            .WithFixture("mastodon/accounts-list.json")
            .WithHeader("Link", $"<{uri}?max_id=7712>; rel=\"next\", <{uri}?since_id=7790>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Statuses.GetRebloggedByAsync(StatusId, Paging.Latest(40));

        handler.Requests.Single().Uri.Query.Should().Be("?limit=40");
        page.Items.Select(account => account.Acct).Should().Equal("bob@example.org", "carol@example.org");
        page.Items[1].Locked.Should().BeTrue();
        page.Next.Should().Be(new Paging(MaxId: "7712"));
        page.Previous.Should().Be(new Paging(SinceId: "7790"));
    }

    [Fact]
    public async Task GetFavoritedBy_SendsItsPath_WithTheOpaqueId() {
        // The path spells the word the British way; WireNames holds it.
        var uri = $"{StatusUri}/{WireNames.FavoritedBy}";
        handler.On(HttpMethod.Get, uri).WithFixture("mastodon/accounts-list.json");

        var page = await handler.CreateMastodonClient().Statuses.GetFavoritedByAsync(StatusId, Paging.Older("7712"));

        var request = handler.Requests.Single();
        request.Uri.GetLeftPart(UriPartial.Path).Should().Be(uri);
        request.Uri.Query.Should().Be("?max_id=7712");
        page.Items.Should().HaveCount(2);
        page.Next.Should().BeNull();
    }

    [Fact]
    public async Task GetContext_ReadsTheAncestorsAndDescendants_WithoutARefresh() {
        handler.On(HttpMethod.Get, StatusUri + "/context").WithFixture("mastodon/context.json");

        var context = await handler.CreateMastodonClient().Statuses.GetContextAsync(StatusId);

        context.Ancestors.Should().ContainSingle().Which.Account.Acct.Should().Be("bob@example.org");
        context.Descendants.Select(status => status.Id).Should().Equal("113597960000000003", "113597970000000004");
        context.Descendants[1].InReplyToId.Should().Be("113597960000000003");
        context.AsyncRefresh.Should().BeNull();
    }

    [Fact]
    public async Task GetContext_ReadsTheAsyncRefreshHeader() {
        handler.On(HttpMethod.Get, StatusUri + "/context")
            .WithFixture("mastodon/context.json")
            .WithHeader("Mastodon-Async-Refresh", "id=\"ImNvbnRleHQ6MTEzNTk3OTQwOnJlZnJlc2gi--4f2a9c\", retry=5, result_count=2");

        var context = await handler.CreateMastodonClient().Statuses.GetContextAsync(StatusId);

        context.Descendants.Should().HaveCount(2);
        var refresh = context.AsyncRefresh!;
        refresh.Id.Should().Be("ImNvbnRleHQ6MTEzNTk3OTQwOnJlZnJlc2gi--4f2a9c");
        refresh.RetryAfter.Should().Be(TimeSpan.FromSeconds(5));
        refresh.ResultCount.Should().Be(2);
        refresh.Status.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetAsyncRefresh_UnwrapsTheRefresh() {
        handler.On(HttpMethod.Get, Base + "/api/v1_alpha/async_refreshes/abc--123")
            .WithBody("""{"async_refresh":{"id":"abc--123","status":"finished","result_count":3}}""");

        var refresh = await handler.CreateMastodonClient().Statuses.GetAsyncRefreshAsync("abc--123");

        refresh.Id.Should().Be("abc--123");
        refresh.Status.Should().Be(AsyncRefreshStatus.Finished);
        refresh.ResultCount.Should().Be(3);
        refresh.RetryAfter.Should().BeNull();
    }

    [Fact]
    public async Task GetAsyncRefresh_WithoutTheWrapper_IsAResponseException() {
        handler.On(HttpMethod.Get, Base + "/api/v1_alpha/async_refreshes/abc").WithBody("{}");

        await handler.CreateMastodonClient().Statuses.Invoking(api => api.GetAsyncRefreshAsync("abc"))
            .Should().ThrowAsync<MastodonResponseException>();
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeSending() {
        var statuses = handler.CreateMastodonClient().Statuses;

        await statuses.Invoking(api => api.GetAsync("")).Should().ThrowAsync<ArgumentException>()
            .WithParameterName("id");
        await statuses.Invoking(api => api.FavoriteAsync("")).Should().ThrowAsync<ArgumentException>()
            .WithParameterName("id");
        await statuses.Invoking(api => api.DeleteAsync("")).Should().ThrowAsync<ArgumentException>()
            .WithParameterName("id");
        await statuses.Invoking(api => api.GetAsyncRefreshAsync("")).Should().ThrowAsync<ArgumentException>()
            .WithParameterName("id");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnId_IsEscapedInThePath() {
        handler.On(HttpMethod.Get, StatusesUri + "/a%2Fb").WithFixture("mastodon/status-posted.json");

        await handler.CreateMastodonClient().Statuses.GetAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(StatusesUri + "/a%2Fb");
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
