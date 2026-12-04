using System.Net;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class AnnouncementsApiTests {
    private const string AnnouncementsUri = "https://social.example.com/api/v1/announcements";
    private const string AnnouncementUri = AnnouncementsUri + "/8";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetAll_SendsAGet_AndReadsEveryMember() {
        handler.On(HttpMethod.Get, AnnouncementsUri).WithFixture("mastodon/announcements.json");

        var announcements = await handler.CreateMastodonClient().Announcements.GetAllAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(AnnouncementsUri);
        request.Header("Authorization").Should().Be("Bearer token");
        request.Body.Should().BeNull();
        announcements.Should().HaveCount(2);

        var first = announcements[0];
        first.Id.Should().Be("8");
        first.Content.Should().StartWith("<p>The server moves to new hardware on Saturday");
        first.StartsAt.Should().Be(new DateTimeOffset(2026, 12, 12, 8, 0, 0, TimeSpan.Zero));
        first.EndsAt.Should().Be(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
        first.AllDay.Should().BeFalse();
        first.PublishedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero));
        first.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 9, 15, 0, TimeSpan.Zero));
        first.Read.Should().BeFalse();
        first.Mentions.Should().ContainSingle().Which.Should().Be(new AnnouncementAccount {
            Id = "109302436954721982",
            Username = "alice",
            Url = "https://social.example.com/@alice",
            Acct = "alice",
        });
        first.Statuses.Should().ContainSingle().Which.Should().Be(new AnnouncementStatus {
            Id = "113598300000000001",
            Url = "https://social.example.com/@alice/113598300000000001",
        });
        first.Tags.Should().ContainSingle().Which.Name.Should().Be("maintenance");
        first.Emojis.Should().ContainSingle().Which.Shortcode.Should().Be("teapot");
        first.Reactions.Should().HaveCount(2);
        first.Reactions[0].Should().Be(new AnnouncementReaction { Name = "👍", Count = 12, Me = true });
        first.Reactions[1].Should().Be(new AnnouncementReaction {
            Name = "train_wave",
            Count = 3,
            Me = false,
            Url = "https://files.example.com/custom_emojis/images/train_wave/original/train_wave.gif",
            StaticUrl = "https://files.example.com/custom_emojis/images/train_wave/static/train_wave.png",
        });
        first.ReactionsAllowed.Should().BeTrue();

        var second = announcements[1];
        second.AllDay.Should().BeTrue();
        second.StartsAt.Should().Be(new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero));
        second.Read.Should().BeTrue();
        second.Mentions.Should().BeEmpty();
        second.Reactions.Should().BeEmpty();
        second.ReactionsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task GetAll_FromAServerBefore50_HasNoReactionsAllowed_AndMissingListsReadAsEmpty() {
        handler.On(HttpMethod.Get, AnnouncementsUri).WithBody(
            """
            [{"id":"3","content":"<p>Welcome!</p>","starts_at":null,"ends_at":null,"all_day":false,
              "published_at":"2026-01-01T00:00:00.000Z","updated_at":"2026-01-01T00:00:00.000Z",
              "mentions":null,"reactions":[{"name":"👋","count":"2"}]}]
            """);

        var announcement = (await handler.CreateMastodonClient().Announcements.GetAllAsync()).Single();

        announcement.ReactionsAllowed.Should().BeNull();
        announcement.Read.Should().BeNull();
        announcement.StartsAt.Should().BeNull();
        announcement.EndsAt.Should().BeNull();
        announcement.Mentions.Should().BeEmpty();
        announcement.Statuses.Should().BeEmpty();
        announcement.Tags.Should().BeEmpty();
        announcement.Emojis.Should().BeEmpty();
        var reaction = announcement.Reactions.Single();
        reaction.Count.Should().Be(2);
        reaction.Me.Should().BeNull();
        reaction.Url.Should().BeNull();
        reaction.StaticUrl.Should().BeNull();
    }

    [Fact]
    public async Task GetAll_None_IsAnEmptyList() {
        handler.On(HttpMethod.Get, AnnouncementsUri).WithBody("[]");

        (await handler.CreateMastodonClient().Announcements.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task GetAll_WithoutAToken_IsUnauthorized() {
        handler.On(HttpMethod.Get, AnnouncementsUri)
            .WithStatus(HttpStatusCode.Unauthorized)
            .WithBody("""{"error":"The access token is invalid"}""");

        var act = () => handler.CreateMastodonClient(accessToken: null).Announcements.GetAllAsync();

        await act.Should().ThrowAsync<MastodonUnauthorizedException>();
        handler.Requests.Single().Header("Authorization").Should().BeNull();
    }

    [Fact]
    public async Task Dismiss_PostsWithoutABody_ToTheEscapedId() {
        const string uri = AnnouncementsUri + "/a%2Fb/dismiss";
        handler.On(HttpMethod.Post, uri).WithBody("{}");

        await handler.CreateMastodonClient().Announcements.DismissAsync("a/b");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Dismiss_AnAnnouncementThatIsNotThere_IsNotFound() {
        handler.On(HttpMethod.Post, AnnouncementUri + "/dismiss")
            .WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Announcements.DismissAsync("8");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Theory]
    [InlineData("👍", "%F0%9F%91%8D")]
    [InlineData("train_wave", "train_wave")]
    [InlineData("❤️", "%E2%9D%A4%EF%B8%8F")]
    public async Task AddReaction_PutsTheEscapedName_WithoutABody(string name, string escaped) {
        var uri = AnnouncementUri + "/reactions/" + escaped;
        handler.On(HttpMethod.Put, uri).WithBody("{}");

        await handler.CreateMastodonClient().Announcements.AddReactionAsync("8", name);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Theory]
    [InlineData("👍", "%F0%9F%91%8D")]
    [InlineData("train_wave", "train_wave")]
    public async Task RemoveReaction_DeletesTheEscapedName(string name, string escaped) {
        var uri = AnnouncementUri + "/reactions/" + escaped;
        handler.On(HttpMethod.Delete, uri).WithBody("{}");

        await handler.CreateMastodonClient().Announcements.RemoveReactionAsync("8", name);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task AddReaction_WhenReactionsAreOff_IsABadRequest() {
        handler.On(HttpMethod.Put, AnnouncementUri + "/reactions/train_wave")
            .WithStatus(HttpStatusCode.BadRequest)
            .WithFixture("mastodon/error-400-reactions-disabled.json");

        var act = () => handler.CreateMastodonClient().Announcements.AddReactionAsync("8", "train_wave");

        (await act.Should().ThrowAsync<MastodonBadRequestException>())
            .Which.Error.Should().Be("Emoji reactions are currently not supported on this server");
    }

    [Fact]
    public async Task RemoveReaction_WhenReactionsAreOff_IsABadRequest() {
        handler.On(HttpMethod.Delete, AnnouncementUri + "/reactions/train_wave")
            .WithStatus(HttpStatusCode.BadRequest)
            .WithFixture("mastodon/error-400-reactions-disabled.json");

        var act = () => handler.CreateMastodonClient().Announcements.RemoveReactionAsync("8", "train_wave");

        await act.Should().ThrowAsync<MastodonBadRequestException>();
    }

    [Fact]
    public async Task AddReaction_AnEmojiTheServerDoesNotKnow_IsAValidationError() {
        handler.On(HttpMethod.Put, AnnouncementUri + "/reactions/no_such_emoji")
            .WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: Name is not a recognized emoji"}""");

        var act = () => handler.CreateMastodonClient().Announcements.AddReactionAsync("8", "no_such_emoji");

        await act.Should().ThrowAsync<MastodonValidationException>();
    }

    [Theory]
    [InlineData(null, typeof(ArgumentNullException))]
    [InlineData("", typeof(ArgumentException))]
    [InlineData(" ", typeof(ArgumentException))]
    public async Task AReactionWithoutAName_IsRefusedBeforeSending(string? name, Type exceptionType) {
        var client = handler.CreateMastodonClient();

        var add = async () => await client.Announcements.AddReactionAsync("8", name!);
        var remove = async () => await client.Announcements.RemoveReactionAsync("8", name!);

        var added = (await add.Should().ThrowAsync<ArgumentException>()).Which;
        added.Should().BeOfType(exceptionType);
        added.ParamName.Should().Be("name");
        var removed = (await remove.Should().ThrowAsync<ArgumentException>()).Which;
        removed.Should().BeOfType(exceptionType);
        removed.ParamName.Should().Be("name");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task AnEmptyId_IsRefusedBeforeSending() {
        var client = handler.CreateMastodonClient();

        var dismiss = () => client.Announcements.DismissAsync(string.Empty);
        var add = () => client.Announcements.AddReactionAsync(string.Empty, "train_wave");
        var remove = () => client.Announcements.RemoveReactionAsync(string.Empty, "train_wave");

        (await dismiss.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        (await add.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        (await remove.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        handler.Requests.Should().BeEmpty();
    }
}
