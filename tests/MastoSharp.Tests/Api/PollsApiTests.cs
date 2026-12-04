using System.Text.Json.Nodes;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class PollsApiTests {
    private const string PollUri = "https://social.example.com/api/v1/polls/34830";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Get_SendsItsPath_AndReadsThePoll() {
        handler.On(HttpMethod.Get, PollUri).WithFixture("mastodon/poll.json");

        var poll = await handler.CreateMastodonClient().Polls.GetAsync("34830");

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(PollUri);
        poll.Id.Should().Be("34830");
        poll.ExpiresAt.Should().Be(new DateTimeOffset(2026, 12, 4, 17, 0, 0, TimeSpan.Zero));
        poll.Multiple.Should().BeTrue();
        poll.VotesCount.Should().Be(12);
        poll.VotersCount.Should().Be(7);
        poll.Options.Select(option => option.Title).Should().Equal("Assam", "Darjeeling", "Rooibos");
        poll.Options.Select(option => option.VotesCount).Should().Equal(7, 4, 1);
    }

    [Fact]
    public async Task Vote_WithTwoChoices_PostsThem_AndReadsThePollWithTheUsersVotes() {
        handler.On(HttpMethod.Post, PollUri + "/votes").WithFixture("mastodon/poll.json");

        var poll = await handler.CreateMastodonClient().Polls.VoteAsync("34830", [0, 2]);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(PollUri + "/votes");
        request.Header("Content-Type").Should().StartWith("application/json");
        JsonNode.DeepEquals(JsonNode.Parse(request.Body!), JsonNode.Parse("""{"choices":[0,2]}""")).Should().BeTrue();
        poll.Voted.Should().BeTrue();
        poll.OwnVotes.Should().Equal(0, 2);
    }

    [Fact]
    public async Task Vote_WithNoChoice_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Polls.VoteAsync("34830", []);

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("choices");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Vote_WithANegativeChoice_IsRefused_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Polls.VoteAsync("34830", [1, -1]);

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("choices");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Vote_InAnEndedPoll_IsAValidationException() {
        handler.On(HttpMethod.Post, PollUri + "/votes")
            .WithStatus(System.Net.HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed: The poll has already ended"}""");

        var act = () => handler.CreateMastodonClient().Polls.VoteAsync("34830", [0]);

        (await act.Should().ThrowAsync<MastodonValidationException>())
            .Which.Error.Should().Be("Validation failed: The poll has already ended");
    }

    [Fact]
    public async Task AnEmptyId_IsRefused_BeforeSending() {
        var polls = handler.CreateMastodonClient().Polls;

        (await ((Func<Task>)(() => polls.GetAsync(""))).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("id");
        (await ((Func<Task>)(() => polls.VoteAsync("", [0]))).Should().ThrowAsync<ArgumentException>())
            .Which.ParamName.Should().Be("id");
        handler.Requests.Should().BeEmpty();
    }
}
