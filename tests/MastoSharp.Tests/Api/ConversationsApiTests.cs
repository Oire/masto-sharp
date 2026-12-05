using System.Net;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class ConversationsApiTests {
    private const string Base = "https://social.example.com";
    private const string ConversationsUri = Base + "/api/v1/conversations";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_WithoutPaging_SendsNoParameter() {
        handler.On(HttpMethod.Get, ConversationsUri).WithFixture("mastodon/conversations.json");

        await handler.CreateMastodonClient().Conversations.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(ConversationsUri);
        request.Header("Authorization").Should().Be("Bearer token");
    }

    [Fact]
    public async Task Get_SendsItsPaging() {
        handler.On(HttpMethod.Get, ConversationsUri).WithFixture("mastodon/conversations.json");

        await handler.CreateMastodonClient().Conversations.GetAsync(Paging.Older("113598300000000003", 40));

        handler.Requests.Single().Uri.Query.Should().Be("?max_id=113598300000000003&limit=40");
    }

    [Fact]
    public async Task Get_ReadsTheConversations() {
        handler.On(HttpMethod.Get, ConversationsUri).WithFixture("mastodon/conversations.json");

        var page = await handler.CreateMastodonClient().Conversations.GetAsync();

        page.Items.Should().HaveCount(2);

        var unread = page.Items[0];
        unread.Id.Should().Be("418450");
        unread.Unread.Should().BeTrue();
        unread.Accounts.Should().ContainSingle().Which.Acct.Should().Be("bob@example.org");
        unread.LastStatus.Should().NotBeNull();
        unread.LastStatus!.Id.Should().Be("113598300000000003");
        unread.LastStatus.Visibility.Should().Be(StatusVisibility.Direct);

        var read = page.Items[1];
        read.Id.Should().Be("418377");
        read.Unread.Should().BeFalse();
        read.Accounts.Select(account => account.Acct).Should().Equal("bob@example.org", "carol@example.org");
        read.LastStatus.Should().BeNull();
    }

    [Fact]
    public async Task APage_ReadsItsNeighbors_FromTheLinkHeader() {
        handler.On(HttpMethod.Get, ConversationsUri)
            .WithFixture("mastodon/conversations.json")
            .WithHeader(
                "Link",
                $"<{ConversationsUri}?max_id=113598100000000001>; rel=\"next\", "
                + $"<{ConversationsUri}?min_id=113598300000000003>; rel=\"prev\"");

        var page = await handler.CreateMastodonClient().Conversations.GetAsync();

        page.Next.Should().Be(new Paging(MaxId: "113598100000000001"));
        page.Previous.Should().Be(new Paging(MinId: "113598300000000003"));
    }

    [Fact]
    public async Task Delete_SendsADelete_ToTheConversation() {
        handler.On(HttpMethod.Delete, ConversationsUri + "/418450").WithBody("{}");

        await handler.CreateMastodonClient().Conversations.DeleteAsync("418450");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(ConversationsUri + "/418450");
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Delete_OfAnUnknownConversation_IsNotFound() {
        handler.On(HttpMethod.Delete, ConversationsUri + "/1")
            .WithStatus(HttpStatusCode.NotFound)
            .WithFixture("mastodon/error.json");

        var act = () => handler.CreateMastodonClient().Conversations.DeleteAsync("1");

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task MarkRead_PostsToItsPath_AndReturnsTheConversation() {
        handler.On(HttpMethod.Post, ConversationsUri + "/418450/read").WithFixture("mastodon/conversation.json");

        var conversation = await handler.CreateMastodonClient().Conversations.MarkReadAsync("418450");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(ConversationsUri + "/418450/read");
        request.Body.Should().BeNull();
        conversation.Id.Should().Be("418450");
        conversation.LastStatus!.Account.Acct.Should().Be("bob@example.org");
    }

    [Fact]
    public async Task AnId_IsEscapedInThePath() {
        handler.On(HttpMethod.Post, ConversationsUri + "/a%2Fb/read").WithFixture("mastodon/conversation.json");

        await handler.CreateMastodonClient().Conversations.MarkReadAsync("a/b");

        handler.Requests.Single().Uri.AbsoluteUri.Should().Be(ConversationsUri + "/a%2Fb/read");
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeAnythingIsSent() {
        var client = handler.CreateMastodonClient();

        var delete = () => client.Conversations.DeleteAsync(string.Empty);
        var markRead = () => client.Conversations.MarkReadAsync(string.Empty);

        (await delete.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        (await markRead.Should().ThrowAsync<ArgumentException>()).WithParameterName("id");
        handler.Requests.Should().BeEmpty();
    }
}
