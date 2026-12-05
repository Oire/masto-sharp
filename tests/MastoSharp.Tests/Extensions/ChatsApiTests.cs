using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Oire.MastoSharp.Api;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Extensions;

/// <summary>
/// <see cref="ChatsApi"/>: Pleroma's chat paths and bodies, the chats and messages read, the chat
/// notification and the chat stream event.
/// </summary>
public class ChatsApiTests {
    private const string Base = "https://social.example.com";
    private const string ChatsUri = Base + "/api/v1/pleroma/chats";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task GetAll_SendsTheV2Path_AndReadsThePage() {
        handler.On(HttpMethod.Get, Base + "/api/v2/pleroma/chats")
            .WithFixture("pleroma/chats.json")
            .WithHeader("Link", $"<{Base}/api/v2/pleroma/chats?max_id=8>; rel=\"next\"");

        var page = await handler.CreateMastodonClient().Chats.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(Base + "/api/v2/pleroma/chats");
        page.Items.Select(chat => chat.Id).Should().Equal("7", "8");
        page.Next!.MaxId.Should().Be("8");
        var chat = page.Items[0];
        chat.Account.Username.Should().Be("frank");
        chat.Account.AcceptsChatMessages.Should().BeTrue();
        chat.Unread.Should().Be(2);
        chat.Pinned.Should().BeFalse();
        chat.UpdatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 9, 25, 0, TimeSpan.Zero));
        var message = chat.LastMessage!;
        message.Content.Should().BeNull();
        message.Attachment!.Description.Should().Be("The cover of the club's next book");
        message.Attachment.Type.Should().Be(MediaType.Image);
        page.Items[1].LastMessage.Should().BeNull();
        page.Items[1].Pinned.Should().BeTrue();
        page.Items[1].Account.Acct.Should().Be("gwen@example.org");
    }

    [Fact]
    public async Task GetAll_WithMutedAndPinnedOnly_SendsBoth_AndThePaging() {
        handler.On(HttpMethod.Get, Base + "/api/v2/pleroma/chats").WithFixture("pleroma/chats.json");

        await handler.CreateMastodonClient().Chats.GetAsync(
            withMuted: true, pinnedOnly: true, paging: new Paging { MaxId = "9", Limit = 5 });

        handler.Requests.Single().Uri.Query.Should().Be("?with_muted=true&pinned=true&max_id=9&limit=5");
    }

    [Fact]
    public async Task GetOrCreate_PostsTheAccountPath() {
        handler.On(HttpMethod.Post, ChatsUri + "/by-account-id/AdXG8aBcDeFgHiJk03").WithFixture("pleroma/chat.json");

        var chat = await handler.CreateMastodonClient().Chats.GetOrCreateAsync("AdXG8aBcDeFgHiJk03");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Body.Should().BeNull();
        chat.Id.Should().Be("7");
    }

    [Fact]
    public async Task Get_ReadsOneChat_WithItsIdEscaped() {
        handler.On(HttpMethod.Get, ChatsUri + "/a%2Fb").WithFixture("pleroma/chat.json");

        var chat = await handler.CreateMastodonClient().Chats.GetByIdAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(ChatsUri + "/a%2Fb");
        chat.Account.DisplayName.Should().Be("Frank");
    }

    [Fact]
    public async Task GetMessages_ReadsThePage_NewestFirst() {
        handler.On(HttpMethod.Get, ChatsUri + "/7/messages").WithFixture("pleroma/chat-messages.json");

        var page = await handler.CreateMastodonClient().Chats.GetMessagesAsync("7", new Paging { Limit = 3 });

        handler.Requests.Single().Uri.Query.Should().Be("?limit=3");
        page.Items.Select(message => message.Id)
            .Should().Equal("AdXH3aBcDeFgHiJk12", "AdXH3aBcDeFgHiJk11", "AdXH3aBcDeFgHiJk10");
        var sent = page.Items[1];
        sent.ChatId.Should().Be("7");
        sent.AccountId.Should().Be("AdXG8aBcDeFgHiJk01");
        sent.Content.Should().Be("Yes, at seven.");
        sent.Unread.Should().BeFalse();
        sent.IdempotencyKey.Should().Be("c0ffee-42");
        sent.CreatedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 9, 20, 0, TimeSpan.Zero));
        page.Items[2].IdempotencyKey.Should().BeNull();
        page.Items[2].Unread.Should().BeTrue();
        page.Items[2].Emojis.Should().BeEmpty();
        page.Items[2].Card.Should().BeNull();
    }

    [Fact]
    public async Task Send_PostsTheContentAndMedia_WithTheGivenKey() {
        handler.On(HttpMethod.Post, ChatsUri + "/7/messages").WithFixture("pleroma/chat-message.json");

        var message = await handler.CreateMastodonClient().Chats.SendAsync(
            "7", new ChatMessageParameters { Content = "Yes, at seven.", MediaId = "m1", IdempotencyKey = "c0ffee-42" });

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Header("Idempotency-Key").Should().Be("c0ffee-42");
        AssertJson(request.Body, """{"content":"Yes, at seven.","media_id":"m1"}""");
        message.IdempotencyKey.Should().Be("c0ffee-42");
    }

    [Fact]
    public async Task Send_WithoutAKey_SendsANewOne_EachCall_AndLeavesOutWhatIsNotGiven() {
        handler.On(HttpMethod.Post, ChatsUri + "/7/messages").WithFixture("pleroma/chat-message.json");
        var chats = handler.CreateMastodonClient().Chats;

        await chats.SendAsync("7", new ChatMessageParameters { Content = "One" });
        await chats.SendAsync("7", new ChatMessageParameters { MediaId = "m2" });

        var keys = handler.Requests.Select(request => request.Header("Idempotency-Key")).ToList();
        // The same format as a post's key.
        keys.Should().AllSatisfy(key => Guid.TryParseExact(key, "D", out _).Should().BeTrue());
        keys.Should().OnlyHaveUniqueItems();
        AssertJson(handler.Requests[0].Body, """{"content":"One"}""");
        AssertJson(handler.Requests[1].Body, """{"media_id":"m2"}""");
    }

    [Fact]
    public async Task Send_WithNeitherTextNorMedia_IsRefused_BeforeAnyRequest() {
        var act = () => handler.CreateMastodonClient().Chats.SendAsync("7", new ChatMessageParameters { Content = " " });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteMessage_SendsDelete_AndReadsTheMessage() {
        handler.On(HttpMethod.Delete, ChatsUri + "/7/messages/AdXH3aBcDeFgHiJk11").WithFixture("pleroma/chat-message.json");

        var message = await handler.CreateMastodonClient().Chats.DeleteMessageAsync("7", "AdXH3aBcDeFgHiJk11");

        handler.Requests.Single().Method.Should().Be(HttpMethod.Delete);
        message.Id.Should().Be("AdXH3aBcDeFgHiJk11");
    }

    [Fact]
    public async Task MarkRead_PostsTheLastReadId() {
        handler.On(HttpMethod.Post, ChatsUri + "/7/read").WithFixture("pleroma/chat.json");

        var chat = await handler.CreateMastodonClient().Chats.MarkReadAsync("7", "AdXH3aBcDeFgHiJk12");

        AssertJson(handler.Requests.Single().Body, """{"last_read_id":"AdXH3aBcDeFgHiJk12"}""");
        chat.Id.Should().Be("7");
    }

    [Fact]
    public async Task MarkMessageRead_PostsTheMessagePath() {
        handler.On(HttpMethod.Post, ChatsUri + "/7/messages/AdXH3aBcDeFgHiJk11/read")
            .WithFixture("pleroma/chat-message.json");

        await handler.CreateMastodonClient().Chats.MarkMessageReadAsync("7", "AdXH3aBcDeFgHiJk11");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task PinAndUnpin_PostTheirPaths() {
        handler.On(HttpMethod.Post, ChatsUri + "/7/pin").WithFixture("pleroma/chat.json");
        handler.On(HttpMethod.Post, ChatsUri + "/7/unpin").WithFixture("pleroma/chat.json");
        var chats = handler.CreateMastodonClient().Chats;

        await chats.PinAsync("7");
        await chats.UnpinAsync("7");

        handler.Requests.Select(request => request.Uri.AbsolutePath)
            .Should().Equal("/api/v1/pleroma/chats/7/pin", "/api/v1/pleroma/chats/7/unpin");
    }

    [Fact]
    public async Task EmptyIds_AreRefused_WithTheCallersParameterName() {
        var chats = handler.CreateMastodonClient().Chats;

        (await FluentActions.Awaiting(() => chats.GetByIdAsync("")).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("chatId");
        (await FluentActions.Awaiting(() => chats.GetOrCreateAsync("")).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("accountId");
        (await FluentActions.Awaiting(() => chats.DeleteMessageAsync("7", "")).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("messageId");
        (await FluentActions.Awaiting(() => chats.MarkReadAsync("7", "")).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("lastReadId");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task ARecipientThatRefusesChats_IsABadRequest() {
        handler.On(HttpMethod.Post, ChatsUri + "/7/messages")
            .WithStatus(HttpStatusCode.BadRequest)
            .WithBody("""{"error":"Recipient does not exist"}""");

        var act = () => handler.CreateMastodonClient().Chats.SendAsync("7", new ChatMessageParameters { Content = "Hi" });

        (await act.Should().ThrowAsync<MastodonBadRequestException>()).Which.Error.Should().Be("Recipient does not exist");
    }

    [Fact]
    public void AChatMention_ReadsItsTypeAndMessage() {
        var notification = JsonSerializer.Deserialize(
            Fixture.Read("pleroma/notification-chat-mention.json"), MastodonJsonContext.Default.Notification)!;

        notification.Type.Should().Be(NotificationType.PleromaChatMention);
        notification.Account.Username.Should().Be("frank");
        notification.Status.Should().BeNull();
        var message = notification.ChatMessage!;
        message.ChatId.Should().Be("7");
        message.Content.Should().Be("Are we still on for the book club?");
    }

    [Fact]
    public async Task ChatMentions_AreAskedForByType() {
        handler.On(HttpMethod.Get, Base + "/api/v1/notifications").WithBody("[]");

        await handler.CreateMastodonClient().Notifications.GetAsync(
            new NotificationParameters { Types = [NotificationType.PleromaChatMention] });

        handler.Requests.Single().Uri.Query.Should().Be("?types[]=pleroma%3Achat_mention");
    }

    [Fact]
    public void AChatUpdate_IsAChatUpdateEvent_OnTheChatStream() {
        using var logs = new CapturingLoggerProvider();
        var parser = new StreamMessageParser(logs.CreateLogger("Streaming"));

        var streamEvent = parser.Parse(Fixture.Read("pleroma/stream-chat-update.json"))
            .Should().BeOfType<ChatUpdateEvent>().Subject;

        streamEvent.Streams.Should().Equal(StreamName.UserPleromaChat.Name);
        streamEvent.Chat.Id.Should().Be("7");
        streamEvent.Chat.LastMessage!.Id.Should().Be("AdXH3aBcDeFgHiJk12");
    }

    [Fact]
    public void AChatUpdateThatDoesNotRead_IsAnUnknownEvent() {
        using var logs = new CapturingLoggerProvider();
        var parser = new StreamMessageParser(logs.CreateLogger("Streaming"));

        var streamEvent = parser.Parse("""{"stream":["user"],"event":"pleroma:chat_update","payload":"[1]"}""");

        streamEvent.Should().BeOfType<UnknownStreamEvent>().Which.EventName.Should().Be("pleroma:chat_update");
    }

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
