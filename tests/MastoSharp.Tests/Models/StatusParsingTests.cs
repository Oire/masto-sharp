using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Models;

public class StatusParsingTests {
    [Fact]
    public void TheMastodonStatus_ReadsEveryField() {
        var status = Read("mastodon/status.json");

        status.Id.Should().Be("113597841203456789");
        status.Uri.Should().Be("https://example.com/users/alice/statuses/113597841203456789");
        status.Url.Should().Be("https://example.com/@alice/113597841203456789");
        status.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 14, 22, 5, 123, TimeSpan.Zero));
        status.EditedAt.Should().Be(new DateTimeOffset(2026, 12, 3, 14, 30, 0, TimeSpan.Zero));
        status.Account.Username.Should().Be("alice");
        status.Account.LastStatusAt.Should().Be(new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        status.Content.Should().StartWith("<p>Hello <span class=\"h-card\">");
        status.Text.Should().BeNull();
        status.Visibility.Should().Be(StatusVisibility.Unlisted);
        status.Sensitive.Should().BeTrue();
        status.SpoilerText.Should().Be("Hot drinks");
        status.Language.Should().Be("en");
        status.MediaAttachments.Should().BeEmpty();
        status.InReplyToId.Should().Be("113597841203456700");
        status.InReplyToAccountId.Should().Be("109302436954721990");
        status.Reblog.Should().BeNull();
        status.Poll.Should().BeNull();
        status.Quote.Should().BeNull();
        status.ReblogsCount.Should().Be(3);
        status.FavoritesCount.Should().Be(14);
        status.QuotesCount.Should().Be(2);
        status.RepliesCount.Should().Be(5);
        status.Favorited.Should().BeTrue();
        status.Reblogged.Should().BeFalse();
        status.Muted.Should().BeFalse();
        status.Bookmarked.Should().BeTrue();
        status.Pinned.Should().BeFalse();
        status.Filtered.Should().BeEmpty();

        var mention = status.Mentions.Should().ContainSingle().Subject;
        mention.Id.Should().Be("109302436954721990");
        mention.Username.Should().Be("bob");
        mention.Url.Should().Be("https://example.org/@bob");
        mention.Acct.Should().Be("bob@example.org");

        var tag = status.Tags.Should().ContainSingle().Subject;
        tag.Name.Should().Be("tea");
        tag.Url.Should().Be("https://example.com/tags/tea");
        tag.Id.Should().BeNull();
        tag.History.Should().BeEmpty();
        tag.Following.Should().BeNull();

        var emoji = status.Emojis.Should().ContainSingle().Subject;
        emoji.Shortcode.Should().Be("teapot");
        emoji.VisibleInPicker.Should().BeFalse();
        emoji.Category.Should().BeNull();

        status.Application!.Name.Should().Be("Example Client");
        status.Application.Website.Should().Be("https://client.example.com");

        var card = status.Card!;
        card.Url.Should().Be("https://news.example.org/trains");
        card.Title.Should().Be("Night trains are back");
        card.Description.Should().Be("A look at the new sleeper routes.");
        card.Type.Should().Be(PreviewCardType.Link);
        card.AuthorName.Should().Be("Bob Example");
        card.AuthorUrl.Should().Be("https://news.example.org/authors/bob");
        card.ProviderName.Should().Be("Example News");
        card.ProviderUrl.Should().Be("https://news.example.org");
        card.Html.Should().BeEmpty();
        card.Width.Should().Be(400);
        card.Height.Should().Be(225);
        card.Image.Should().Be("https://files.example.com/cache/preview_cards/images/trains.jpg");
        card.EmbedUrl.Should().BeEmpty();
        card.Blurhash.Should().Be("UcQmF#ay~qofj[WBj[j[~qof9Fayofofayay");
        card.MissingAttribution.Should().BeFalse();
        card.PublishedAt.Should().Be(new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.Zero));
        var author = card.Authors.Should().ContainSingle().Subject;
        author.Name.Should().Be("Bob Example");
        author.Url.Should().Be("https://news.example.org/authors/bob");
        author.Account!.Acct.Should().Be("bob@example.org");

        status.QuoteApproval!.Automatic.Should().Equal(ApprovalAudience.Public);
        status.QuoteApproval.Manual.Should().BeEmpty();
        status.QuoteApproval.CurrentUser.Should().Be(ApprovalOutcome.Automatic);
    }

    [Fact]
    public void AReblog_CarriesTheBoostedStatusInside() {
        var status = Read("mastodon/status-reblog.json");

        status.Url.Should().BeNull();
        status.Content.Should().BeEmpty();
        status.Account.Username.Should().Be("bob");
        status.Reblogged.Should().BeTrue();
        status.Pinned.Should().BeNull();
        status.QuoteApproval.Should().BeNull();

        var inner = status.Reblog!;
        inner.Id.Should().Be("113597841203456790");
        inner.Account.Username.Should().Be("alice");
        inner.Content.Should().Be("<p>The kettle is on.</p>");
        inner.ReblogsCount.Should().Be(1);
        inner.Reblog.Should().BeNull();
    }

    [Fact]
    public void AFullQuote_ReadsTheQuotedStatus_AndItsId() {
        var status = Read("mastodon/status-quote.json");

        var quote = status.Quote!;
        quote.State.Should().Be(QuoteState.Accepted);
        quote.State.IsDisplayable.Should().BeTrue();
        quote.QuotedStatus!.Content.Should().Be("<p>The kettle is on.</p>");
        quote.QuotedStatusId.Should().Be("113597841203456790");

        // Inside the quoted status, Mastodon sends the shallow form.
        var nested = quote.QuotedStatus.Quote!;
        nested.State.Should().Be(QuoteState.Accepted);
        nested.QuotedStatus.Should().BeNull();
        nested.QuotedStatusId.Should().Be("113597000000000001");

        status.QuoteApproval!.Automatic.Should().BeEmpty();
        status.QuoteApproval.Manual.Should().Equal(ApprovalAudience.Followers, new ApprovalAudience("some_new_group"));
        status.QuoteApproval.CurrentUser.Should().Be(ApprovalOutcome.Denied);
    }

    [Fact]
    public void AShallowPendingQuote_HasNoStatusAndNoId() {
        var quote = Read("mastodon/status-quote-shallow.json").Quote!;

        quote.State.Should().Be(QuoteState.Pending);
        quote.State.IsDisplayable.Should().BeFalse();
        quote.QuotedStatus.Should().BeNull();
        quote.QuotedStatusId.Should().BeNull();
    }

    [Fact]
    public void AnUnknownQuoteState_IsKept_AndIsNotDisplayable() {
        var quote = JsonSerializer.Deserialize(
            """{"state": "awaiting_moon", "quoted_status_id": "5", "extra": {"a": [1, 2]}}""",
            MastodonJsonContext.Default.Quote)!;

        quote.State.Value.Should().Be("awaiting_moon");
        quote.State.IsDisplayable.Should().BeFalse();
        quote.QuotedStatusId.Should().Be("5");
    }

    [Fact]
    public void APoll_ReadsItsOptionsVotesAndEmoji() {
        var poll = Read("mastodon/status-poll.json").Poll!;

        poll.Id.Should().Be("34830");
        poll.ExpiresAt.Should().Be(new DateTimeOffset(2026, 12, 4, 17, 0, 0, TimeSpan.Zero));
        poll.Expired.Should().BeFalse();
        poll.Multiple.Should().BeTrue();
        poll.VotesCount.Should().Be(10);
        poll.VotersCount.Should().Be(6);
        poll.Options.Select(o => o.Title).Should().Equal("Assam", "Darjeeling :leaf:", "Rooibos");
        poll.Options.Select(o => o.VotesCount).Should().Equal(6, 4, 0);
        poll.Emojis.Should().ContainSingle().Which.Shortcode.Should().Be("leaf");
        poll.Voted.Should().BeTrue();
        poll.OwnVotes.Should().Equal(0, 1);
    }

    [Fact]
    public void Media_ReadsItsMetaAndFocus_AndKeepsAnUnknownType() {
        var status = Read("mastodon/status-media.json");
        status.Visibility.Should().Be(StatusVisibility.Private);
        status.MediaAttachments.Should().HaveCount(3);

        var image = status.MediaAttachments[0];
        image.Id.Should().Be("22345792");
        image.Type.Should().Be(MediaType.Image);
        image.Url.Should().EndWith("/original/viaduct.jpeg");
        image.PreviewUrl.Should().EndWith("/small/viaduct.jpeg");
        image.RemoteUrl.Should().BeNull();
        image.Description.Should().Be("A stone railway viaduct crossing a green valley");
        image.Blurhash.Should().Be("UFBWY:8_0Jxv4mx]t8t64.%M-:IUWGWAt6M}");
        image.Meta!.Original!.Width.Should().Be(640);
        image.Meta.Original.Height.Should().Be(480);
        image.Meta.Original.Size.Should().Be("640x480");
        image.Meta.Original.Aspect.Should().BeApproximately(1.3333, 0.0001);
        image.Meta.Small!.Width.Should().Be(461);
        image.Meta.Focus!.X.Should().Be(-0.27);
        image.Meta.Focus.Y.Should().Be(0.51);

        var video = status.MediaAttachments[1];
        video.Type.Should().Be(MediaType.Video);
        video.RemoteUrl.Should().Be("https://example.org/media/train.mp4");
        video.Description.Should().BeNull();
        var meta = video.Meta!;
        meta.Length.Should().Be("0:01:28.65");
        meta.Duration.Should().Be(88.65);
        meta.Fps.Should().Be(24);
        meta.Size.Should().Be("1280x720");
        meta.Width.Should().Be(1280);
        meta.Height.Should().Be(720);
        meta.Aspect.Should().BeApproximately(1.7778, 0.0001);
        meta.AudioEncode.Should().Be("aac (LC) (mp4a / 0x6134706D)");
        meta.AudioBitrate.Should().Be("44100 Hz");
        meta.AudioChannels.Should().Be("stereo");
        meta.Original!.FrameRate.Should().Be("6159375/249269");
        meta.Original.Duration.Should().Be(88.654);
        meta.Original.Bitrate.Should().Be(862056);
        meta.Focus.Should().BeNull();

        var unknown = status.MediaAttachments[2];
        unknown.Type.Value.Should().Be("hologram");
        unknown.Type.Should().NotBe(MediaType.Unknown);
        unknown.Url.Should().BeNull();
        unknown.Meta.Should().BeNull();
    }

    [Fact]
    public void Filtered_ReadsEachMatchedFilter_WithItsKeywordAndStatusMatches() {
        var filtered = Read("mastodon/status-filtered.json").Filtered;
        filtered.Should().HaveCount(2);

        var first = filtered[0];
        first.Filter.Id.Should().Be("3");
        first.Filter.Title.Should().Be("Finale");
        first.Filter.Context.Should().Equal(
            FilterContext.Home, FilterContext.Public, FilterContext.Thread, new FilterContext("somewhere_new"));
        first.Filter.ExpiresAt.Should().Be(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
        first.Filter.FilterAction.Should().Be(FilterAction.Warn);
        first.Filter.Keywords.Should().BeEmpty();
        first.Filter.Statuses.Should().BeEmpty();
        first.KeywordMatches.Should().Equal("finale", "spoilers");
        first.StatusMatches.Should().BeEmpty();

        var second = filtered[1];
        second.Filter.Context.Should().Equal(FilterContext.Notifications, FilterContext.Account);
        second.Filter.ExpiresAt.Should().BeNull();
        second.Filter.FilterAction.Should().Be(FilterAction.Blur);
        var keyword = second.Filter.Keywords.Should().ContainSingle().Subject;
        keyword.Id.Should().Be("7");
        keyword.Keyword.Should().Be("finale");
        keyword.WholeWord.Should().BeTrue();
        var filterStatus = second.Filter.Statuses.Should().ContainSingle().Subject;
        filterStatus.Id.Should().Be("8");
        filterStatus.StatusId.Should().Be("113598300000000040");
        second.KeywordMatches.Should().BeEmpty();
        second.StatusMatches.Should().Equal("113598300000000040");
    }

    [Fact]
    public void AGoToSocialStatus_ReadsItsUlids_AndDefaultsWhatItLeavesOut() {
        var status = Read("gotosocial/status.json");

        status.Id.Should().Be("01JE5Q8XKQ8M4V0Y6Z5C2B1A9D");
        status.Account.Id.Should().Be("01HQ3Z8XKQ8M4V0Y6Z5C2B1A9D");
        status.Account.Uri.Should().BeEmpty();
        status.Account.Group.Should().BeFalse();
        status.Account.LastStatusAt.Should().Be(new DateTimeOffset(2026, 12, 3, 14, 22, 5, TimeSpan.Zero));
        status.FavoritesCount.Should().Be(2);
        status.Application!.Website.Should().BeNull();
        status.EditedAt.Should().BeNull();
        status.Text.Should().BeNull();
        status.Quote.Should().BeNull();
        status.QuoteApproval.Should().BeNull();
        status.QuotesCount.Should().Be(0);
        status.Pinned.Should().BeNull();
        status.Filtered.Should().BeEmpty();
    }

    [Theory]
    [InlineData("akkoma/status.json", "AdXF8sXQbVRh2CsJV2")]
    [InlineData("pleroma/status.json", "AdXG9pQrStUvWxYz01")]
    public void AnAkkomaOrPleromaStatus_ReadsTheLocalVisibility(string fixture, string id) {
        var status = Read(fixture);

        status.Id.Should().Be(id);
        status.Visibility.Value.Should().Be("local");
        status.Visibility.Should().Be(StatusVisibility.Local);
        status.Visibility.Should().NotBe(StatusVisibility.Public);
        status.Pinned.Should().BeFalse();
        status.Application.Should().BeNull();
        status.Account.LastStatusAt!.Value.Offset.Should().Be(TimeSpan.Zero);
        status.Account.LastStatusAt.Value.Date.Should().Be(new DateTime(2026, 12, 3));
    }

    [Fact]
    public void AFullTag_ReadsItsHistory_FromUnixDaysAndCountsInStrings() {
        var tag = JsonSerializer.Deserialize(
            """
            {
              "id": "802",
              "name": "caturday",
              "url": "https://example.com/tags/caturday",
              "history": [
                {"day": "1764806400", "accounts": "53", "uses": "56"},
                {"day": "1764720000", "accounts": "0", "uses": "0"}
              ],
              "following": true,
              "featuring": false
            }
            """,
            MastodonJsonContext.Default.Tag)!;

        tag.Id.Should().Be("802");
        tag.Name.Should().Be("caturday");
        tag.Following.Should().BeTrue();
        tag.Featuring.Should().BeFalse();
        tag.History.Should().HaveCount(2);
        tag.History[0].Day.Should().Be(new DateTimeOffset(2025, 12, 4, 0, 0, 0, TimeSpan.Zero));
        tag.History[0].Accounts.Should().Be(53);
        tag.History[0].Uses.Should().Be(56);
        tag.History[1].Uses.Should().Be(0);
    }

    [Fact]
    public void NullAndMissingCollections_ReadAsEmpty() {
        var status = JsonSerializer.Deserialize(
            """
            {
              "id": "1",
              "account": {"id": "2", "fields": null, "emojis": null, "roles": null},
              "media_attachments": null,
              "mentions": null,
              "tags": null,
              "emojis": null,
              "filtered": null,
              "poll": {"id": "3", "options": null, "emojis": null, "own_votes": null},
              "card": {"url": "https://example.com/", "authors": null},
              "quote_approval": {"automatic": null, "manual": null, "current_user": null},
              "reblog": {"id": "4"}
            }
            """,
            MastodonJsonContext.Default.Status)!;

        status.MediaAttachments.Should().BeEmpty();
        status.Mentions.Should().BeEmpty();
        status.Tags.Should().BeEmpty();
        status.Emojis.Should().BeEmpty();
        status.Filtered.Should().BeEmpty();
        status.Account.Fields.Should().BeEmpty();
        status.Account.Emojis.Should().BeEmpty();
        status.Account.Roles.Should().BeEmpty();
        status.Poll!.Options.Should().BeEmpty();
        status.Poll.Emojis.Should().BeEmpty();
        status.Poll.OwnVotes.Should().BeEmpty();
        status.Card!.Authors.Should().BeEmpty();
        status.QuoteApproval!.Automatic.Should().BeEmpty();
        status.QuoteApproval.Manual.Should().BeEmpty();
        status.QuoteApproval.CurrentUser.Value.Should().BeNull();

        // Missing altogether, in the reblog.
        status.Reblog!.MediaAttachments.Should().BeEmpty();
        status.Reblog.Account.Fields.Should().BeEmpty();
        status.Reblog.Visibility.Value.Should().BeNull();
    }

    private static Status Read(string fixture) =>
        JsonSerializer.Deserialize(Fixture.Read(fixture), MastodonJsonContext.Default.Status)!;
}
