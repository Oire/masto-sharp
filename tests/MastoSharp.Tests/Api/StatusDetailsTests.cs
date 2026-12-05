using System.Text.Json.Nodes;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class StatusDetailsTests {
    private const string Base = "https://social.example.com";
    private const string StatusId = "113598100000000001";
    private const string StatusUri = Base + "/api/v1/statuses/" + StatusId;

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Edit_SendsTheWholeNewVersion_AsJson() {
        var body = JsonNode.Parse(Fixture.Read("mastodon/status-posted.json"))!;
        body["edited_at"] = "2026-12-04T10:45:00.000Z";
        handler.On(HttpMethod.Put, StatusUri).WithBody(body.ToJsonString());

        var status = await handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters {
            Text = "The night train was forty minutes late again.",
            Language = "en",
            QuoteApprovalPolicy = QuoteApprovalPolicy.Nobody,
        });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(StatusUri);
        request.Header("Content-Type").Should().StartWith("application/json");
        request.Header("Idempotency-Key").Should().BeNull();
        AssertJson(request.Body, """
            {
              "status": "The night train was forty minutes late again.",
              "spoiler_text": "",
              "sensitive": false,
              "language": "en",
              "media_ids": [],
              "quote_approval_policy": "nobody"
            }
            """);
        status.EditedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 45, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Edit_WithMediaAttributes_SendsThemForTheAttachedMedia() {
        handler.On(HttpMethod.Put, StatusUri).WithFixture("mastodon/status-media.json");

        await handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters {
            Text = "The viaduct at dawn.",
            SpoilerText = "Heights",
            Sensitive = true,
            MediaIds = ["22345792", "22345793"],
            MediaAttributes = [
                new MediaAttributeParameters {
                    Id = "22345792",
                    Description = "A red train crossing a stone viaduct in morning mist",
                    Focus = new MediaFocus { X = 0.25, Y = -0.5 },
                },
                new MediaAttributeParameters { Id = "22345793", Description = "" },
            ],
        });

        AssertJson(handler.Requests.Single().Body, """
            {
              "status": "The viaduct at dawn.",
              "spoiler_text": "Heights",
              "sensitive": true,
              "media_ids": ["22345792", "22345793"],
              "media_attributes": [
                {
                  "id": "22345792",
                  "description": "A red train crossing a stone viaduct in morning mist",
                  "focus": "0.25,-0.5"
                },
                { "id": "22345793", "description": "" }
              ]
            }
            """);
    }

    [Fact]
    public async Task Edit_APollInMarkdown_SendsThePollAndTheContentType() {
        handler.On(HttpMethod.Put, StatusUri).WithFixture("mastodon/status-poll.json");

        await handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters {
            Text = "Which tea goes with a **long** train ride?",
            Poll = new PollParameters { Options = ["Assam", "Darjeeling"], ExpiresIn = TimeSpan.FromHours(6) },
            ContentType = StatusContentType.Markdown,
        });

        AssertJson(handler.Requests.Single().Body, """
            {
              "status": "Which tea goes with a **long** train ride?",
              "spoiler_text": "",
              "sensitive": false,
              "media_ids": [],
              "poll": { "options": ["Assam", "Darjeeling"], "expires_in": 21600 },
              "content_type": "text/markdown"
            }
            """);
    }

    [Fact]
    public async Task Edit_WithTheSourcesContentType_KeepsIt_AndWithoutOne_SendsNone() {
        handler.On(HttpMethod.Put, StatusUri).WithFixture("mastodon/status-posted.json");
        var statuses = handler.CreateMastodonClient().Statuses;

        await statuses.EditAsync(StatusId, new EditStatusParameters {
            Text = "Late again.",
            ContentType = new StatusSource().ContentType,
        });

        JsonNode.Parse(handler.Requests.Single().Body!)!.AsObject().ContainsKey("content_type").Should().BeFalse();
    }

    [Fact]
    public async Task Edit_WithoutTextMediaOrPoll_IsSent_ForTheServerToJudge() {
        handler.On(HttpMethod.Put, StatusUri).WithFixture("mastodon/status-quote.json");

        // A quote keeps its quote through an edit, and Mastodon takes it with no text; the client
        // cannot tell whether the status quotes another.
        await handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters());

        AssertJson(handler.Requests.Single().Body, """{"spoiler_text":"","sensitive":false,"media_ids":[]}""");
    }

    [Fact]
    public async Task Edit_WithMediaAndAPoll_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters {
            MediaIds = ["22345792"],
            Poll = new PollParameters { Options = ["Yes", "No"], ExpiresIn = TimeSpan.FromHours(1) },
        });

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Edit_WithAttributesForMediaNotInMediaIds_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters {
            Text = "The viaduct.",
            MediaAttributes = [new MediaAttributeParameters { Id = "22345792", Description = "A viaduct" }],
        });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Edit_WithAFocusOutOfRange_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Statuses.EditAsync(StatusId, new EditStatusParameters {
            MediaIds = ["22345792"],
            MediaAttributes = [new MediaAttributeParameters { Id = "22345792", Focus = new MediaFocus { X = 1.5 } }],
        });

        await act.Should().ThrowAsync<ArgumentException>();
        handler.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Edit_ClearingADescription_IsRefused_WhenDescriptionsAreRequired(string description) {
        var client = handler.CreateMastodonClient(options: new MastodonClientOptions { RequireMediaDescriptions = true });

        var act = () => client.Statuses.EditAsync(StatusId, new EditStatusParameters {
            MediaIds = ["22345792"],
            MediaAttributes = [new MediaAttributeParameters { Id = "22345792", Description = description }],
        });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("Description");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Edit_LeavingADescriptionAsItIs_IsAllowed_WhenDescriptionsAreRequired() {
        handler.On(HttpMethod.Put, StatusUri).WithFixture("mastodon/status-media.json");
        var client = handler.CreateMastodonClient(options: new MastodonClientOptions { RequireMediaDescriptions = true });

        await client.Statuses.EditAsync(StatusId, new EditStatusParameters {
            MediaIds = ["22345792"],
            MediaAttributes = [new MediaAttributeParameters { Id = "22345792", Focus = new MediaFocus { X = 0, Y = 1 } }],
        });

        AssertJson(handler.Requests.Single().Body, """
            {
              "spoiler_text": "",
              "sensitive": false,
              "media_ids": ["22345792"],
              "media_attributes": [{ "id": "22345792", "focus": "0,1" }]
            }
            """);
    }

    [Fact]
    public async Task GetHistory_ReadsThreeRevisions_OldestFirst() {
        handler.On(HttpMethod.Get, StatusUri + "/history").WithFixture("mastodon/status-history.json");

        var history = await handler.CreateMastodonClient().Statuses.GetHistoryAsync(StatusId);

        handler.Requests.Single().Method.Should().Be(HttpMethod.Get);
        history.Should().HaveCount(3);
        history.Select(edit => edit.CreatedAt).Should().BeInAscendingOrder();

        var first = history[0];
        first.Content.Should().Be("<p>Which tea goes with a long train ride?</p>");
        first.SpoilerText.Should().BeEmpty();
        first.Sensitive.Should().BeFalse();
        first.Account.Acct.Should().Be("alice");
        first.Poll!.Options.Select(option => option.Title).Should().Equal("Assam", "Darjeeling");
        first.Emojis.Should().BeEmpty();
        first.Quote.Should().BeNull();

        history[1].Poll!.Options.Select(option => option.Title).Should().Equal("Assam", "Darjeeling", "Genmaicha :leaf:");
        history[1].Emojis.Should().ContainSingle().Which.Shortcode.Should().Be("leaf");

        var last = history[2];
        last.SpoilerText.Should().Be("Tea opinions");
        last.Sensitive.Should().BeTrue();
        last.MediaAttachments.Should().BeEmpty();
        last.Quote!.State.Should().Be(QuoteState.Accepted);
        last.Quote.QuotedStatusId.Should().Be("113597950000000002");
    }

    [Fact]
    public async Task GetSource_ReadsTheMarkdownContentType() {
        handler.On(HttpMethod.Get, StatusUri + "/source").WithFixture("mastodon/status-source.json");

        var source = await handler.CreateMastodonClient().Statuses.GetSourceAsync(StatusId);

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(StatusUri + "/source");
        source.Id.Should().Be(StatusId);
        source.Text.Should().Be("**Late** again: the night train was forty minutes behind.");
        source.SpoilerText.Should().Be("Rail delays");
        source.ContentType.Should().Be(StatusContentType.Markdown);
    }

    [Fact]
    public async Task GetSource_WithoutAContentType_ReadsNone() {
        handler.On(HttpMethod.Get, StatusUri + "/source")
            .WithBody("""{"id":"113598100000000001","text":"Late again.","spoiler_text":""}""");

        var source = await handler.CreateMastodonClient().Statuses.GetSourceAsync(StatusId);

        source.ContentType.Value.Should().BeNull();
        source.SpoilerText.Should().BeEmpty();
    }

    [Fact]
    public async Task Translate_WithALanguage_SendsIt_AndReadsTheTranslation() {
        handler.On(HttpMethod.Post, StatusUri + "/translate").WithFixture("mastodon/translation.json");

        var translation = await handler.CreateMastodonClient().Statuses.TranslateAsync(StatusId, "de");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        AssertJson(request.Body, """{"lang":"de"}""");
        translation.Content.Should().Be("<p>Welcher Tee passt zu einer langen Zugfahrt?</p>");
        translation.SpoilerText.Should().Be("Teemeinungen");
        translation.Poll!.Id.Should().Be("34830");
        translation.Poll.Options.Select(option => option.Title).Should().Equal("Assam", "Darjeeling", "Rotbusch");
        translation.MediaAttachments.Should().BeEmpty();
        translation.Language.Should().Be("de");
        translation.DetectedSourceLanguage.Should().Be("en");
        translation.Provider.Should().Be("Example Translate");
    }

    [Fact]
    public async Task Translate_WithoutALanguage_SendsNoBody_AndReadsMediaDescriptions() {
        handler.On(HttpMethod.Post, StatusUri + "/translate").WithBody("""
            {
              "content": "<p>Le viaduc à l'aube.</p>",
              "spoiler_text": "",
              "poll": null,
              "media_attachments": [{ "id": "22345792", "description": "Un train rouge sur un viaduc" }],
              "language": "fr",
              "detected_source_language": "en",
              "provider": "Example Translate"
            }
            """);

        var translation = await handler.CreateMastodonClient().Statuses.TranslateAsync(StatusId);

        handler.Requests.Single().Body.Should().BeNull();
        translation.Poll.Should().BeNull();
        var attachment = translation.MediaAttachments.Should().ContainSingle().Subject;
        attachment.Id.Should().Be("22345792");
        attachment.Description.Should().Be("Un train rouge sur un viaduc");
    }

    [Theory]
    [InlineData("pin")]
    [InlineData("unpin")]
    [InlineData("mute")]
    [InlineData("unmute")]
    public async Task EachAction_PostsToItsPath_AndReturnsTheStatusWithItsFlag(string action) {
        var flag = action.EndsWith("pin", StringComparison.Ordinal) ? "pinned" : "muted";
        var value = !action.StartsWith("un", StringComparison.Ordinal);
        var body = JsonNode.Parse(Fixture.Read("mastodon/status-posted.json"))!;
        body[flag] = value;
        handler.On(HttpMethod.Post, $"{StatusUri}/{action}").WithBody(body.ToJsonString());
        var statuses = handler.CreateMastodonClient().Statuses;

        var status = action switch {
            "pin" => await statuses.PinAsync(StatusId),
            "unpin" => await statuses.UnpinAsync(StatusId),
            "mute" => await statuses.MuteConversationAsync(StatusId),
            _ => await statuses.UnmuteConversationAsync(StatusId),
        };

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be($"{StatusUri}/{action}");
        request.Body.Should().BeNull();
        (flag == "pinned" ? status.Pinned : status.Muted).Should().Be(value);
    }

    [Fact]
    public async Task GetQuotes_SendsItsPathAndPaging_AndReadsTheStatusesAndTheirNeighbors() {
        const string uri = StatusUri + "/quotes";
        handler.On(HttpMethod.Get, uri)
            .WithFixture("mastodon/timeline-public.json")
            .WithHeader("Link", $"<{uri}?max_id=511>; rel=\"next\", <{uri}?since_id=530>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Statuses.GetQuotesAsync(StatusId, Paging.Latest(40));

        var request = handler.Requests.Single();
        request.Uri.AbsoluteUri.Should().Be(uri + "?limit=40");
        page.Items.Should().HaveCount(2);
        page.Next.Should().Be(new Paging(MaxId: "511"));
        page.Previous.Should().Be(new Paging(SinceId: "530"));
    }

    [Fact]
    public async Task RevokeQuote_PostsToItsPath_AndReturnsTheQuotingStatus() {
        const string quotingId = "113598000000000010";
        var uri = $"{StatusUri}/quotes/{quotingId}/revoke";
        var body = JsonNode.Parse(Fixture.Read("mastodon/status-quote.json"))!;
        body["quote"] = JsonNode.Parse("""{"state":"revoked","quoted_status":null}""");
        handler.On(HttpMethod.Post, uri).WithBody(body.ToJsonString());

        var quoting = await handler.CreateMastodonClient().Statuses.RevokeQuoteAsync(StatusId, quotingId);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        quoting.Id.Should().Be(quotingId);
        quoting.Quote!.State.Should().Be(QuoteState.Revoked);
        quoting.Quote.QuotedStatus.Should().BeNull();
    }

    [Fact]
    public async Task RevokeQuote_WithAnEmptyQuotingId_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Statuses.RevokeQuoteAsync(StatusId, "");

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("quotingStatusId");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task SetQuotePolicy_PutsThePolicy_AndReadsTheStatus() {
        handler.On(HttpMethod.Put, StatusUri + "/interaction_policy").WithFixture("mastodon/status-posted.json");

        var status = await handler.CreateMastodonClient().Statuses
            .SetQuotePolicyAsync(StatusId, QuoteApprovalPolicy.Followers);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        AssertJson(request.Body, """{"quote_approval_policy":"followers"}""");
        status.QuoteApproval!.Automatic.Should().Equal(ApprovalAudience.Followers);
    }

    [Fact]
    public async Task SetQuotePolicy_WithoutAValue_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Statuses.SetQuotePolicyAsync(StatusId, default);

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("policy");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeSending() {
        var statuses = handler.CreateMastodonClient().Statuses;

        Func<Task>[] calls = [
            () => statuses.EditAsync("", new EditStatusParameters { Text = "Late." }),
            () => statuses.GetHistoryAsync(""),
            () => statuses.GetSourceAsync(""),
            () => statuses.TranslateAsync(""),
            () => statuses.PinAsync(""),
            () => statuses.UnmuteConversationAsync(""),
            () => statuses.GetQuotesAsync(""),
            () => statuses.RevokeQuoteAsync("", "1"),
            () => statuses.SetQuotePolicyAsync("", QuoteApprovalPolicy.Public),
        ];

        foreach (var call in calls) {
            (await call.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("id");
        }

        handler.Requests.Should().BeEmpty();
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
