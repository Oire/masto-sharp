using System.Net;
using System.Text.Json.Nodes;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Api;

public class PushApiTests {
    private const string SubscriptionUri = "https://social.example.com/api/v1/push/subscription";
    private const string Endpoint = "https://push.example.com/send/alice-phone";

    private readonly FakeHttpHandler handler = new();

    [Fact]
    public async Task Subscribe_PostsTheSubscriptionAndItsData_AsJson() {
        handler.On(HttpMethod.Post, SubscriptionUri).WithFixture("mastodon/push-subscription.json");
        var keys = WebPushKeys.Create();
        var parameters = new PushSubscriptionParameters {
            Endpoint = new Uri(Endpoint),
            P256dh = keys.PublicKey,
            Auth = keys.AuthSecret,
            Standard = true,
            Alerts = new() {
                Mention = true,
                Favorite = true,
                Poll = false,
                AdminSignUp = true,
                Other = new Dictionary<NotificationType, bool> { [NotificationType.SeveredRelationships] = true },
            },
            Policy = PushPolicy.Followed,
        };

        var subscription = await handler.CreateMastodonClient().Push.SubscribeAsync(parameters);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.AbsoluteUri.Should().Be(SubscriptionUri);
        request.Header("Authorization").Should().Be("Bearer token");
        var alerts = new JsonObject {
            ["mention"] = true,
            [WireNames.FavoriteNotificationType] = true,
            ["poll"] = false,
            ["admin.sign_up"] = true,
            ["severed_relationships"] = true,
        };
        AssertJson(request.Body, new JsonObject {
            ["subscription"] = new JsonObject {
                ["endpoint"] = Endpoint,
                ["keys"] = new JsonObject { ["p256dh"] = keys.PublicKey, ["auth"] = keys.AuthSecret },
                ["standard"] = true,
            },
            ["data"] = new JsonObject { ["alerts"] = alerts, ["policy"] = "followed" },
        });
        subscription.Id.Should().Be("328183");
    }

    [Fact]
    public async Task Subscribe_WithoutAlertsOrAPolicy_SendsNoData_AndNoStandard() {
        handler.On(HttpMethod.Post, SubscriptionUri).WithFixture("mastodon/push-subscription.json");
        var parameters = new PushSubscriptionParameters {
            Endpoint = new Uri(Endpoint),
            P256dh = "BPublic",
            Auth = "c2VjcmV0",
            Alerts = new(),
            Policy = new PushPolicy(null),
        };

        await handler.CreateMastodonClient().Push.SubscribeAsync(parameters);

        AssertJson(handler.Requests.Single().Body, new JsonObject {
            ["subscription"] = new JsonObject {
                ["endpoint"] = Endpoint,
                ["keys"] = new JsonObject { ["p256dh"] = "BPublic", ["auth"] = "c2VjcmV0" },
            },
        });
    }

    [Fact]
    public async Task Subscribe_RefusesIncompleteParameters_BeforeSending() {
        var push = handler.CreateMastodonClient().Push;
        var valid = new PushSubscriptionParameters { Endpoint = new Uri(Endpoint), P256dh = "BPublic", Auth = "c2VjcmV0" };

        await push.Invoking(api => api.SubscribeAsync(null!)).Should().ThrowAsync<ArgumentNullException>();
        await push.Invoking(api => api.SubscribeAsync(valid with { Endpoint = new Uri("/send", UriKind.Relative) }))
            .Should().ThrowAsync<ArgumentException>().WithParameterName("parameters");
        await push.Invoking(api => api.SubscribeAsync(valid with { P256dh = " " }))
            .Should().ThrowAsync<ArgumentException>().WithParameterName("parameters");
        await push.Invoking(api => api.SubscribeAsync(valid with { Auth = "" }))
            .Should().ThrowAsync<ArgumentException>().WithParameterName("parameters");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_ReadsTheSubscription() {
        handler.On(HttpMethod.Get, SubscriptionUri).WithFixture("mastodon/push-subscription.json");

        var subscription = await handler.CreateMastodonClient().Push.GetAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Get);
        request.Uri.AbsoluteUri.Should().Be(SubscriptionUri);
        subscription.Id.Should().Be("328183");
        subscription.Endpoint.Should().Be(Endpoint);
        subscription.Standard.Should().BeTrue();
        subscription.ServerKey.Should().StartWith("BA_m0dDzk8b3");
        subscription.Policy.Should().Be(PushPolicy.Followed);

        var alerts = subscription.Alerts;
        alerts.Mention.Should().BeTrue();
        alerts.Status.Should().BeFalse();
        alerts.Reblog.Should().BeTrue();
        alerts.Follow.Should().BeTrue();
        alerts.FollowRequest.Should().BeFalse();
        alerts.Favorite.Should().BeNull();
        alerts.Poll.Should().BeFalse();
        alerts.Update.Should().BeFalse();
        alerts.AdminSignUp.Should().BeFalse();
        alerts.AdminReport.Should().BeFalse();
        alerts.Quote.Should().BeTrue();
        alerts.QuotedUpdate.Should().BeFalse();
        alerts.Other.Should().ContainSingle()
            .Which.Should().Be(new KeyValuePair<NotificationType, bool>(NotificationType.SeveredRelationships, true));
        alerts[NotificationType.Mention].Should().BeTrue();
        alerts[NotificationType.SeveredRelationships].Should().BeTrue();
        alerts[NotificationType.Favorite].Should().BeNull();
    }

    [Fact]
    public async Task Get_ReadsTheFavoriteAlert_FlagsSentAsStrings_AndNulls() {
        var alerts = new JsonObject {
            [WireNames.FavoriteNotificationType] = "true",
            ["mention"] = "0",
            ["poll"] = null,
            ["pleroma:emoji_reaction"] = 1,
        };
        handler.On(HttpMethod.Get, SubscriptionUri).WithBody(
            new JsonObject { ["id"] = "9", ["endpoint"] = Endpoint, ["alerts"] = alerts, ["server_key"] = "BKey" }
                .ToJsonString());

        var subscription = await handler.CreateMastodonClient().Push.GetAsync();

        subscription.Alerts.Favorite.Should().BeTrue();
        subscription.Alerts.Mention.Should().BeFalse();
        subscription.Alerts.Poll.Should().BeNull();
        subscription.Alerts[NotificationType.PleromaEmojiReaction].Should().BeTrue();
        subscription.Standard.Should().BeNull();
        subscription.Policy.Value.Should().BeNull();
    }

    [Fact]
    public async Task Get_AnOlderAnswer_WithoutAlerts_HasEmptyAlerts() {
        handler.On(HttpMethod.Get, SubscriptionUri)
            .WithBody("""{"id":12,"endpoint":"https://push.example.com/x","alerts":null,"server_key":"BKey"}""");

        var subscription = await handler.CreateMastodonClient().Push.GetAsync();

        subscription.Id.Should().Be("12");
        subscription.Alerts.Mention.Should().BeNull();
        subscription.Alerts.Other.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_WithoutASubscription_IsNotFound() {
        handler.On(HttpMethod.Get, SubscriptionUri).WithStatus(HttpStatusCode.NotFound)
            .WithBody("""{"error":"Record not found"}""");

        var act = () => handler.CreateMastodonClient().Push.GetAsync();

        await act.Should().ThrowAsync<MastodonNotFoundException>();
    }

    [Fact]
    public async Task Update_PutsTheNewData() {
        handler.On(HttpMethod.Put, SubscriptionUri).WithFixture("mastodon/push-subscription.json");

        var subscription = await handler.CreateMastodonClient().Push.UpdateAsync(
            new PushAlerts { Mention = true, Quote = false }, PushPolicy.None);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Put);
        request.Uri.AbsoluteUri.Should().Be(SubscriptionUri);
        AssertJson(request.Body, new JsonObject {
            ["data"] = new JsonObject {
                ["alerts"] = new JsonObject { ["mention"] = true, ["quote"] = false },
                ["policy"] = "none",
            },
        });
        subscription.Id.Should().Be("328183");
    }

    [Fact]
    public async Task Update_APropertyWins_OverTheSameTypeInOther_AndAnUnknownPolicyIsSentAsGiven() {
        handler.On(HttpMethod.Put, SubscriptionUri).WithFixture("mastodon/push-subscription.json");
        var alerts = new PushAlerts {
            Mention = true,
            Other = new Dictionary<NotificationType, bool> {
                [NotificationType.Mention] = false,
                [NotificationType.Poll] = true,
                [new NotificationType(null)] = true,
            },
        };

        await handler.CreateMastodonClient().Push.UpdateAsync(alerts, new PushPolicy("mutuals"));

        AssertJson(handler.Requests.Single().Body, new JsonObject {
            ["data"] = new JsonObject {
                ["alerts"] = new JsonObject { ["mention"] = true, ["poll"] = true },
                ["policy"] = "mutuals",
            },
        });
        alerts[NotificationType.Mention].Should().BeTrue();
    }

    [Fact]
    public async Task Update_WithNoFlags_AndNoPolicy_SendsEmptyData() {
        handler.On(HttpMethod.Put, SubscriptionUri).WithFixture("mastodon/push-subscription.json");

        await handler.CreateMastodonClient().Push.UpdateAsync(new PushAlerts());

        AssertJson(handler.Requests.Single().Body, new JsonObject { ["data"] = new JsonObject() });
    }

    [Fact]
    public async Task Update_RefusesNullAlerts_BeforeSending() {
        var act = () => handler.CreateMastodonClient().Push.UpdateAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("alerts");
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Unsubscribe_SendsADelete_WithNoBody() {
        handler.On(HttpMethod.Delete, SubscriptionUri).WithBody("{}");

        await handler.CreateMastodonClient().Push.UnsubscribeAsync();

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Delete);
        request.Uri.AbsoluteUri.Should().Be(SubscriptionUri);
        request.Body.Should().BeNull();
    }

    [Fact]
    public async Task Subscribing_KeepsTheKeysAndTheToken_OutOfTheLogsAndToString() {
        const string Token = "push-access-token-QQQ";
        handler.On(HttpMethod.Post, SubscriptionUri).WithFixture("mastodon/push-subscription.json");
        handler.On(HttpMethod.Put, SubscriptionUri).WithStatus(HttpStatusCode.UnprocessableEntity)
            .WithBody("""{"error":"Validation failed"}""");
        using var logs = new CapturingLoggerProvider();
        var client = handler.CreateMastodonClient(Token, new MastodonClientOptions { LoggerFactory = logs });
        var keys = WebPushKeys.Create();
        var privateKey = keys.Export().Split('.')[1];
        var parameters = new PushSubscriptionParameters {
            Endpoint = new Uri(Endpoint),
            P256dh = keys.PublicKey,
            Auth = keys.AuthSecret,
            Alerts = new() { Mention = true },
        };

        await client.Push.SubscribeAsync(parameters);
        var failure = await Record.ExceptionAsync(() => client.Push.UpdateAsync(new PushAlerts { Poll = true }));

        logs.Lines.Should().NotBeEmpty().And.AllSatisfy(line => line.Should().NotContain(Token)
            .And.NotContain(keys.AuthSecret).And.NotContain(privateKey));
        failure.Should().BeOfType<MastodonValidationException>()
            .Which.ToString().Should().NotContain(Token).And.NotContain(keys.AuthSecret);
        parameters.ToString().Should().Contain(keys.PublicKey).And.NotContain(keys.AuthSecret);
        keys.ToString().Should().NotContain(keys.AuthSecret).And.NotContain(privateKey);
    }

    private static void AssertJson(string? actual, JsonNode expected) {
        actual.Should().NotBeNull();
        JsonNode.DeepEquals(JsonNode.Parse(actual!), expected)
            .Should().BeTrue($"the body {actual} should be {expected.ToJsonString()}");
    }
}
