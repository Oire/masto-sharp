using System.Text.Json;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Extensions;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Extensions;

/// <summary>
/// GoToSocial's interaction policies: a status's policy under the names before and after 0.20,
/// every value and an account's URI, the defaults read and changed, and the interaction requests.
/// </summary>
public class InteractionPoliciesTests {
    private const string Base = "https://social.example.com";
    private const string DefaultsUri = Base + "/api/v1/interaction_policies/defaults";
    private const string RequestsUri = Base + "/api/v1/interaction_requests";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public void AStatusPolicy_ReadsTheCurrentNames_EveryValue_AndAnAccountUri() {
        var policy = ReadStatus("gotosocial/status-interaction-policy.json").InteractionPolicy!;

        policy.CanFavorite.AutomaticApproval.Should().Equal(InteractionPolicyValue.Public, InteractionPolicyValue.Me);
        policy.CanFavorite.ManualApproval.Should().BeEmpty();
        policy.CanReply.AutomaticApproval.Should().Equal(
            InteractionPolicyValue.Author, InteractionPolicyValue.Mentioned, InteractionPolicyValue.Me);
        policy.CanReply.ManualApproval.Should().Equal(
            InteractionPolicyValue.Followers, InteractionPolicyValue.Following, InteractionPolicyValue.Mutuals,
            InteractionPolicyValue.ForAccount(new Uri("https://example.org/users/bob")));
        policy.CanReply.ManualApproval[3].IsAccountUri.Should().BeTrue();
        policy.CanReply.ManualApproval[3].Value.Should().Be("https://example.org/users/bob");
        policy.CanReply.ManualApproval[0].IsAccountUri.Should().BeFalse();
        policy.CanReblog.ManualApproval.Should().Equal(InteractionPolicyValue.Public);
    }

    [Fact]
    public void AStatusPolicy_BeforeGoToSocial020_ReadsTheOldNames() {
        var policy = ReadStatus("gotosocial/status.json").InteractionPolicy!;

        policy.CanFavorite.AutomaticApproval.Should().Equal(InteractionPolicyValue.Public, InteractionPolicyValue.Me);
        policy.CanReply.ManualApproval.Should().BeEmpty();
        policy.CanReblog.AutomaticApproval.Should().Equal(InteractionPolicyValue.Public, InteractionPolicyValue.Me);
    }

    [Fact]
    public void AStatusPolicy_IsWrittenUnderTheCurrentNames() {
        var status = ReadStatus("gotosocial/status.json");

        var written = JsonNode.Parse(JsonSerializer.Serialize(status, MastodonJsonContext.Default.Status))!;

        var rule = written["interaction_policy"]![WireNames.CanFavorite]!.AsObject();
        rule.Select(member => member.Key).Should().BeEquivalentTo("automatic_approval", "manual_approval");
        rule["automatic_approval"]!.AsArray().Select(value => value!.GetValue<string>()).Should().Equal("public", "me");
    }

    [Fact]
    public void AStatusWithoutAPolicy_HasNone() =>
        ReadStatus("mastodon/status.json").InteractionPolicy.Should().BeNull();

    [Fact]
    public void AnUnknownValue_IsKept() {
        var rule = JsonSerializer.Deserialize(
            """{"automatic_approval":["everyone_nice"],"manual_approval":[]}""",
            MastodonJsonContext.Default.InteractionPolicyRule)!;

        rule.AutomaticApproval.Should().ContainSingle().Which.Value.Should().Be("everyone_nice");
        rule.AutomaticApproval[0].Should().NotBe(InteractionPolicyValue.Public);
    }

    [Fact]
    public void ForAccount_RefusesARelativeUri() {
        var act = () => InteractionPolicyValue.ForAccount(new Uri("/users/bob", UriKind.Relative));

        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("accountUri");
    }

    [Fact]
    public async Task GetDefaults_ReadsEachVisibility() {
        handler.On(HttpMethod.Get, DefaultsUri).WithFixture("gotosocial/interaction-policies-defaults.json");

        var defaults = await handler.CreateMastodonClient().InteractionPolicies.GetDefaultsAsync();

        handler.Requests.Single().Method.Should().Be(HttpMethod.Get);
        defaults.Direct!.CanReply.AutomaticApproval.Should().Equal(
            InteractionPolicyValue.Author, InteractionPolicyValue.Mentioned, InteractionPolicyValue.Me);
        defaults.Private!.CanFavorite.AutomaticApproval.Should().Contain(InteractionPolicyValue.Followers);
        defaults.Unlisted!.CanReblog.AutomaticApproval
            .Should().Equal(InteractionPolicyValue.Public, InteractionPolicyValue.Me);
        defaults.Public!.CanReply.ManualApproval.Should().Equal(InteractionPolicyValue.Public);
    }

    [Fact]
    public async Task UpdateDefaults_PatchesEveryVisibility_UnderBothNames_AndNullForTheServersDefault() {
        handler.On(HttpMethod.Patch, DefaultsUri).WithFixture("gotosocial/interaction-policies-defaults.json");
        var everyone = new InteractionPolicyRule { AutomaticApproval = [InteractionPolicyValue.Public] };
        var policies = new DefaultInteractionPolicies {
            Public = new InteractionPolicy {
                CanFavorite = everyone,
                CanReply = new InteractionPolicyRule {
                    AutomaticApproval = [InteractionPolicyValue.Author],
                    ManualApproval = [InteractionPolicyValue.ForAccount(new Uri("https://example.org/users/bob"))],
                },
                CanReblog = everyone,
            },
        };

        await handler.CreateMastodonClient().InteractionPolicies.UpdateDefaultsAsync(policies);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Patch);
        var everyoneJson = """
            {"automatic_approval":["public"],"manual_approval":[],"always":["public"],"with_approval":[]}
            """;
        AssertJson(request.Body, $$"""
            {
              "direct": null,
              "private": null,
              "unlisted": null,
              "public": {
                "{{WireNames.CanFavorite}}": {{everyoneJson}},
                "can_reply": {
                  "automatic_approval": ["author"],
                  "manual_approval": ["https://example.org/users/bob"],
                  "always": ["author"],
                  "with_approval": ["https://example.org/users/bob"]
                },
                "can_reblog": {{everyoneJson}}
              }
            }
            """);
    }

    [Fact]
    public async Task GetRequests_ReadsThePage() {
        handler.On(HttpMethod.Get, RequestsUri).WithFixture("gotosocial/interaction-requests.json");

        var page = await handler.CreateMastodonClient().InteractionRequests.GetAsync();

        handler.Requests.Single().Uri.Query.Should().BeEmpty();
        var reply = page.Items[0];
        reply.Id.Should().Be("01JE5R0000000000000000000A");
        reply.Type.Should().Be(InteractionRequestType.Reply);
        reply.Account.Acct.Should().Be("bob@example.org");
        reply.Status.Id.Should().Be("01JE5Q8XKQ8M4V0Y6Z5C2B1A9F");
        reply.Reply!.InReplyToId.Should().Be("01JE5Q8XKQ8M4V0Y6Z5C2B1A9F");
        reply.AcceptedAt.Should().BeNull();
        reply.RejectedAt.Should().BeNull();
        var reblog = page.Items[1];
        reblog.Type.Should().Be(InteractionRequestType.Reblog);
        reblog.Reply.Should().BeNull();
        reblog.AcceptedAt.Should().Be(new DateTimeOffset(2026, 12, 4, 10, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task GetRequests_SendsOnlyTheFiltersThatDifferFromTheDefault_AndThePaging() {
        handler.On(HttpMethod.Get, RequestsUri).WithBody("[]");

        await handler.CreateMastodonClient().InteractionRequests.GetAsync(
            new InteractionRequestParameters { StatusId = "01JE5Q8XKQ8M4V0Y6Z5C2B1A9F", Favorites = false, Reblogs = false },
            new Paging { Limit = 80 });

        handler.Requests.Single().Uri.Query.Should().Be(
            $"?status_id=01JE5Q8XKQ8M4V0Y6Z5C2B1A9F&{WireNames.Favorites}=false&reblogs=false&limit=80");
    }

    [Fact]
    public async Task GetRequests_LeavingOutEveryKind_IsRefused_BeforeAnyRequest() {
        var act = () => handler.CreateMastodonClient().InteractionRequests.GetAsync(
            new InteractionRequestParameters { Favorites = false, Replies = false, Reblogs = false });

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public void AFavoriteRequest_ReadsItsType_FromTheWiresSpelling() {
        var json = $$"""{"id":"r1","type":"{{WireNames.FavoriteInteraction}}","created_at":"2026-12-04T10:05:00.000Z"}""";

        var request = JsonSerializer.Deserialize(json, MastodonJsonContext.Default.InteractionRequest)!;

        request.Type.Should().Be(InteractionRequestType.Favorite);
        request.Status.Id.Should().BeEmpty();
    }

    [Theory]
    [InlineData("GetById", "GET", "")]
    [InlineData("Accept", "POST", "/authorize")]
    [InlineData("Reject", "POST", "/reject")]
    public async Task EachRequestMethod_SendsItsPath(string action, string method, string suffix) {
        var uri = RequestsUri + "/01JE5R0000000000000000000A" + suffix;
        handler.On(new HttpMethod(method), uri).WithBody(
            JsonNode.Parse(Fixture.Read("gotosocial/interaction-requests.json"))![0]!.ToJsonString());
        var requests = handler.CreateMastodonClient().InteractionRequests;

        var result = action switch {
            "GetById" => await requests.GetByIdAsync("01JE5R0000000000000000000A"),
            "Accept" => await requests.AcceptAsync("01JE5R0000000000000000000A"),
            _ => await requests.RejectAsync("01JE5R0000000000000000000A"),
        };

        var request = handler.Requests.Single();
        request.Method.Method.Should().Be(method);
        request.Uri.AbsoluteUri.Should().Be(uri);
        request.Body.Should().BeNull();
        result.Type.Should().Be(InteractionRequestType.Reply);
    }

    [Fact]
    public async Task AnEmptyRequestId_IsRefused() {
        var act = () => handler.CreateMastodonClient().InteractionRequests.AcceptAsync("");

        (await act.Should().ThrowAsync<ArgumentException>()).Which.ParamName.Should().Be("id");
    }

    private static Status ReadStatus(string fixture) =>
        JsonSerializer.Deserialize(Fixture.Read(fixture), MastodonJsonContext.Default.Status)!;

    private static void AssertJson(string? actual, string expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), JsonNode.Parse(expected))
            .Should().BeTrue($"the body {actual} should be {expected}");
    }
}
