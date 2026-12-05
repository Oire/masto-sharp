using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Models;

/// <summary>
/// Every model round-trips through the public <see cref="MastodonJsonContext"/>: a fixture
/// parsed, serialized, parsed again and serialized again gives the same JSON text both times, and
/// the first serialization keeps every member of the fixture but those the library leaves out on
/// purpose (<c>IgnoredMembers</c>), so a member lost on reading cannot pass unseen. Record
/// equality is not the test, because it compares the models' lists by reference. Later
/// tasks add their fixtures here.
/// </summary>
public class RoundTripTests {
    // Members of a fixture the library leaves out on purpose, by fixture, with the reason; a path
    // names the member and everything under it.
    private static readonly Dictionary<string, string[]> IgnoredMembers = new(StringComparer.Ordinal) {
        // Akkoma's and Pleroma's own objects beyond the fields the library reads (Task 30), and the
        // older character limit, which configuration.statuses.max_characters carries.
        ["akkoma/instance-v1.json"] = [
            "$.max_toot_chars", "$.pleroma.metadata.account_activation_required",
            "$.pleroma.metadata.fields_limits", "$.pleroma.vapid_public_key",
        ],
        ["akkoma/status.json"] = ["$.account.akkoma", "$.account.source", "$.akkoma"],
        // Akkoma's embedded quote is read into Status.Quote, a Quote holding the post, and written as
        // Mastodon's quote.quoted_status.
        ["akkoma/status-quote.json"] = ["$.quote"],
        // Whether a notification is read is the markers' business; Pleroma's per-notification flags
        // are not read.
        ["akkoma/notification-emoji-reaction.json"] = ["$.pleroma"],
        ["pleroma/notification-chat-mention.json"] = ["$.pleroma"],
        ["pleroma/notification-emoji-reaction-custom.json"] = ["$.pleroma"],
        // A notification's reaction says which emoji; its count, size and the viewer's own flag
        // belong to the post's reactions, which the library reads there.
        ["fedibird/notification-emoji-reaction.json"] = [
            "$.emoji_reaction.count", "$.emoji_reaction.height", "$.emoji_reaction.me", "$.emoji_reaction.width",
        ],
        // Fedibird's expires_action (mute or delete) is not read: expiring posts read only their time.
        ["fedibird/status-expiring.json"] = ["$.expires_action"],
        // Fedibird's emoji_reactioned (whether the viewer reacted) is in each reaction's Me.
        ["fedibird/status-reactions.json"] = ["$.emoji_reactioned"],
        // Iceshrimp.NET's total is the sum of the reactions' counts.
        ["iceshrimp/status-reactions.json"] = ["$.reactions_count"],
        // GoToSocial's plain-text description, its custom CSS flag and its thumbnail's media type are
        // not read; its policy lists are read under their newer names (automatic_approval and
        // manual_approval), and written so; its accounts' RSS flag and role name are not read.
        ["gotosocial/instance-v2.json"] = [
            "$.configuration.accounts.allow_custom_css", "$.description_text", "$.thumbnail.type",
        ],
        ["gotosocial/instance-v2-plain-http.json"] = ["$.description_text"],
        ["gotosocial/status.json"] = [
            "$.account.enable_rss", "$.account.role", "$.interaction_policy.can_favourite.always",
            "$.interaction_policy.can_favourite.with_approval", "$.interaction_policy.can_reblog.always",
            "$.interaction_policy.can_reblog.with_approval", "$.interaction_policy.can_reply.always",
            "$.interaction_policy.can_reply.with_approval",
        ],
        // The posting app's internal ID and the rate-limit flag are the server's own bookkeeping,
        // and scheduled_at inside params repeats the scheduled post's own; an attachment's text_url,
        // which Mastodon no longer sends, is not read.
        ["mastodon/scheduled-status.json"] = [
            "$.params.application_id", "$.params.scheduled_at", "$.params.with_rate_limit",
        ],
        ["mastodon/scheduled-statuses.json"] = [
            "$[].media_attachments[].text_url", "$[].params.application_id", "$[].params.scheduled_at",
            "$[].params.with_rate_limit",
        ],
        // glitch-soc's content_type on a post: the format it was written in, which the post's source
        // (Statuses.GetSourceAsync) carries.
        ["mastodon/status-local-only-glitch.json"] = ["$.content_type"],
    };

    public static TheoryData<string> StatusFixtures => [
        "mastodon/status.json",
        "mastodon/status-reblog.json",
        "mastodon/status-quote.json",
        "mastodon/status-quote-shallow.json",
        "mastodon/status-poll.json",
        "mastodon/status-media.json",
        "mastodon/status-filtered.json",
        "mastodon/status-posted.json",
        "mastodon/status-tagged-collection.json",
        "gotosocial/status.json",
        "akkoma/status.json",
        "pleroma/status.json",
        "akkoma/status-reactions.json",
        "pleroma/status-reactions-custom.json",
        "fedibird/status-reactions.json",
        "fedibird/status-expiring.json",
        "iceshrimp/status-reactions.json",
        "sharkey/status-reactions.json",
        "mitra/status-reactions.json",
        "pleroma/status-extensions.json",
        "akkoma/status-quote.json",
        "mastodon/status-local-only-glitch.json",
        "gotosocial/status-interaction-policy.json",
    ];

    public static TheoryData<string> AccountFixtures => ["mastodon/account.json"];

    public static TheoryData<string> CredentialAccountFixtures => [
        "mastodon/credential-account.json",
        "mastodon/credential-account-pending.json",
    ];

    public static TheoryData<string> InstanceFixtures => [
        "mastodon/instance-v2.json",
        "mastodon/instance-v2-glitch.json",
        "gotosocial/instance-v2.json",
        "gotosocial/instance-v2-plain-http.json",
    ];

    public static TheoryData<string> LegacyInstanceFixtures => [
        "mastodon/instance-v1.json",
        "gotosocial/instance-v1.json",
        "akkoma/instance-v1.json",
        "pleroma/instance-v1.json",
    ];

    [Theory]
    [MemberData(nameof(StatusFixtures))]
    public void AStatus_RoundTrips(string fixture) => AssertRoundTrips(fixture, MastodonJsonContext.Default.Status);

    [Theory]
    [MemberData(nameof(AccountFixtures))]
    public void AnAccount_RoundTrips(string fixture) => AssertRoundTrips(fixture, MastodonJsonContext.Default.Account);

    [Theory]
    [MemberData(nameof(CredentialAccountFixtures))]
    public void ACredentialAccount_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.CredentialAccount);

    [Theory]
    [MemberData(nameof(InstanceFixtures))]
    public void AnInstance_RoundTrips(string fixture) => AssertRoundTrips(fixture, MastodonJsonContext.Default.Instance);

    [Theory]
    [MemberData(nameof(LegacyInstanceFixtures))]
    public void ALegacyInstance_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.LegacyInstance);

    [Theory]
    [InlineData("mastodon/timeline-home.json")]
    [InlineData("mastodon/timeline-public.json")]
    public void ATimeline_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.IReadOnlyListStatus);

    [Theory]
    [InlineData("mastodon/notifications.json")]
    [InlineData("gotosocial/notifications.json")]
    public void ANotificationList_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.IReadOnlyListNotification);

    [Theory]
    [InlineData("pleroma/reactions-by.json")]
    public void AListOfReactionsWithTheirAccounts_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.IReadOnlyListEmojiReactionAccounts);

    [Theory]
    [InlineData("akkoma/notification-emoji-reaction.json")]
    [InlineData("pleroma/notification-emoji-reaction-custom.json")]
    [InlineData("fedibird/notification-emoji-reaction.json")]
    [InlineData("mastodon/notification-added-to-collection.json")]
    public void AnEmojiReactionNotification_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.Notification);

    [Theory]
    [InlineData("mastodon/media-processed.json")]
    [InlineData("mastodon/media-processing.json")]
    [InlineData("mastodon/media-video-processed.json")]
    public void AMediaAttachment_RoundTrips(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.MediaAttachment);

    [Theory]
    [InlineData("mastodon/notifications-grouped.json")]
    [InlineData("mastodon/notifications-grouped-partial.json")]
    public void GroupedNotifications_RoundTrip(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.GroupedNotificationsResults);

    [Fact]
    public void TheOtherServersExtensions_RoundTrip() {
        AssertRoundTrips("pleroma/chats.json", MastodonJsonContext.Default.IReadOnlyListChat);
        AssertRoundTrips("pleroma/chat.json", MastodonJsonContext.Default.Chat);
        AssertRoundTrips("pleroma/chat-messages.json", MastodonJsonContext.Default.IReadOnlyListChatMessage);
        AssertRoundTrips("pleroma/chat-message.json", MastodonJsonContext.Default.ChatMessage);
        AssertRoundTrips("pleroma/notification-chat-mention.json", MastodonJsonContext.Default.Notification);
        AssertRoundTrips("pleroma/markers.json", MastodonJsonContext.Default.TimelineMarkers);
        AssertRoundTrips(
            "gotosocial/interaction-policies-defaults.json", MastodonJsonContext.Default.DefaultInteractionPolicies);
        AssertRoundTrips(
            "gotosocial/interaction-requests.json", MastodonJsonContext.Default.IReadOnlyListInteractionRequest);
    }

    [Fact]
    public void TheStatusesMethodsModels_RoundTrip() {
        AssertRoundTrips("mastodon/scheduled-status.json", MastodonJsonContext.Default.ScheduledStatus);
        AssertRoundTrips("mastodon/context.json", MastodonJsonContext.Default.StatusContext);
        AssertRoundTrips("mastodon/accounts-list.json", MastodonJsonContext.Default.IReadOnlyListAccount);
    }

    [Fact]
    public void TheStatusDetailsModels_RoundTrip() {
        AssertRoundTrips("mastodon/status-history.json", MastodonJsonContext.Default.IReadOnlyListStatusEdit);
        AssertRoundTrips("mastodon/status-source.json", MastodonJsonContext.Default.StatusSource);
        AssertRoundTrips("mastodon/translation.json", MastodonJsonContext.Default.StatusTranslation);
        AssertRoundTrips("mastodon/poll.json", MastodonJsonContext.Default.Poll);
        AssertRoundTrips("mastodon/scheduled-statuses.json", MastodonJsonContext.Default.IReadOnlyListScheduledStatus);
    }

    [Fact]
    public void TheAccountsMethodsModels_RoundTrip() {
        AssertRoundTrips("mastodon/relationships.json", MastodonJsonContext.Default.IReadOnlyListRelationship);
        AssertRoundTrips("mastodon/familiar-followers.json", MastodonJsonContext.Default.IReadOnlyListFamiliarFollowers);
        AssertRoundTrips("mastodon/featured-tags.json", MastodonJsonContext.Default.IReadOnlyListFeaturedTag);
        AssertRoundTrips("mastodon/lists.json", MastodonJsonContext.Default.IReadOnlyListMastodonList);
    }

    [Fact]
    public void TheList_RoundTrips() =>
        AssertRoundTrips("mastodon/list.json", MastodonJsonContext.Default.MastodonList);

    [Fact]
    public void TheFilters_RoundTrip() {
        AssertRoundTrips("mastodon/filters.json", MastodonJsonContext.Default.IReadOnlyListFilter);
        AssertRoundTrips("mastodon/filter.json", MastodonJsonContext.Default.Filter);
        AssertRoundTrips("mastodon/filter-keywords.json", MastodonJsonContext.Default.IReadOnlyListFilterKeyword);
        AssertRoundTrips("mastodon/filter-statuses.json", MastodonJsonContext.Default.IReadOnlyListFilterStatus);
    }

    [Fact]
    public void TheModerationMethodsModels_RoundTrip() {
        AssertRoundTrips("mastodon/follow-requests.json", MastodonJsonContext.Default.IReadOnlyListAccount);
        AssertRoundTrips("mastodon/blocks.json", MastodonJsonContext.Default.IReadOnlyListAccount);
        AssertRoundTrips("mastodon/mutes.json", MastodonJsonContext.Default.IReadOnlyListMutedAccount);
        AssertRoundTrips("mastodon/user-domain-blocks.json", MastodonJsonContext.Default.IReadOnlyListString);
        AssertRoundTrips("mastodon/report.json", MastodonJsonContext.Default.Report);
    }

    [Fact]
    public void TheTags_RoundTrip() {
        AssertRoundTrips("mastodon/tag.json", MastodonJsonContext.Default.Tag);
        AssertRoundTrips("mastodon/followed-tags.json", MastodonJsonContext.Default.IReadOnlyListTag);
    }

    [Fact]
    public void TheDiscoveryModels_RoundTrip() {
        AssertRoundTrips("mastodon/search.json", MastodonJsonContext.Default.SearchResults);
        AssertRoundTrips("mastodon/trends-tags.json", MastodonJsonContext.Default.IReadOnlyListTag);
        AssertRoundTrips("mastodon/trends-statuses.json", MastodonJsonContext.Default.IReadOnlyListStatus);
        AssertRoundTrips("mastodon/trends-links.json", MastodonJsonContext.Default.IReadOnlyListTrendsLink);
        AssertRoundTrips("mastodon/directory.json", MastodonJsonContext.Default.IReadOnlyListAccount);
        AssertRoundTrips("mastodon/suggestions.json", MastodonJsonContext.Default.IReadOnlyListAccountSuggestion);
    }

    [Fact]
    public void TheNotificationPolicyAndRequests_RoundTrip() {
        AssertRoundTrips("mastodon/notification-policy.json", MastodonJsonContext.Default.NotificationPolicy);
        AssertRoundTrips(
            "mastodon/notification-requests.json", MastodonJsonContext.Default.IReadOnlyListNotificationRequest);
    }

    [Fact]
    public void TheCollections_RoundTrip() {
        AssertRoundTrips("mastodon/collection-with-accounts.json", MastodonJsonContext.Default.CollectionWithAccounts);
        AssertRoundTrips(Unwrap("mastodon/collection.json", "collection"), MastodonJsonContext.Default.Collection);
        AssertRoundTrips(
            Unwrap("mastodon/collections.json", "collections"), MastodonJsonContext.Default.IReadOnlyListCollection);
        AssertRoundTrips(
            Unwrap("mastodon/collection-item.json", "collection_item"), MastodonJsonContext.Default.CollectionItem);
    }

    [Fact]
    public void TheAnnouncementsAndAnnualReports_RoundTrip() {
        AssertRoundTrips("mastodon/announcements.json", MastodonJsonContext.Default.IReadOnlyListAnnouncement);
        AssertRoundTrips("mastodon/annual-reports.json", MastodonJsonContext.Default.AnnualReportsResults);
    }

    [Fact]
    public void TheAdminAccountsAndReports_RoundTrip() {
        AssertRoundTrips("mastodon/admin-account.json", MastodonJsonContext.Default.AdminAccount);
        AssertRoundTrips("mastodon/admin-accounts.json", MastodonJsonContext.Default.IReadOnlyListAdminAccount);
        AssertRoundTrips("mastodon/admin-report.json", MastodonJsonContext.Default.AdminReport);
        AssertRoundTrips("mastodon/admin-reports.json", MastodonJsonContext.Default.IReadOnlyListAdminReport);
    }

    [Fact]
    public void TheAdminServerEntities_RoundTrip() {
        AssertRoundTrips(
            "mastodon/admin-domain-blocks.json", MastodonJsonContext.Default.IReadOnlyListAdminDomainBlock);
        AssertRoundTrips(
            "mastodon/admin-domain-allows.json", MastodonJsonContext.Default.IReadOnlyListAdminDomainAllow);
        AssertRoundTrips(
            "mastodon/admin-email-domain-blocks.json", MastodonJsonContext.Default.IReadOnlyListAdminEmailDomainBlock);
        AssertRoundTrips("mastodon/admin-ip-blocks.json", MastodonJsonContext.Default.IReadOnlyListAdminIpBlock);
        AssertRoundTrips(
            "mastodon/admin-canonical-email-blocks.json",
            MastodonJsonContext.Default.IReadOnlyListAdminCanonicalEmailBlock);
        AssertRoundTrips("mastodon/admin-tags.json", MastodonJsonContext.Default.IReadOnlyListAdminTag);
        AssertRoundTrips("mastodon/admin-trends-links.json", MastodonJsonContext.Default.IReadOnlyListAdminTrendsLink);
        AssertRoundTrips(
            "mastodon/admin-trends-statuses.json", MastodonJsonContext.Default.IReadOnlyListAdminTrendsStatus);
        AssertRoundTrips(
            "mastodon/admin-link-publishers.json", MastodonJsonContext.Default.IReadOnlyListAdminLinkPublisher);
        AssertRoundTrips("mastodon/admin-dimensions.json", MastodonJsonContext.Default.IReadOnlyListAdminDimension);
        AssertRoundTrips("mastodon/admin-measures.json", MastodonJsonContext.Default.IReadOnlyListAdminMeasure);
        AssertRoundTrips("mastodon/admin-retention.json", MastodonJsonContext.Default.IReadOnlyListAdminCohort);
        AssertRoundTrips(
            "mastodon/admin-server-checks.json", MastodonJsonContext.Default.IReadOnlyListAdminServerCheck);
    }

    [Fact]
    public void APushSubscription_RoundTrips() =>
        AssertRoundTrips("mastodon/push-subscription.json", MastodonJsonContext.Default.WebPushSubscription);

    [Fact]
    public void TheStreamedAnnouncement_RoundTrips() {
        using var message = JsonDocument.Parse(Fixture.Read("mastodon/stream-announcement.json"));

        AssertJsonRoundTrips(
            message.RootElement.GetProperty("payload").GetString()!, MastodonJsonContext.Default.Announcement);
    }

    [Theory]
    [InlineData("mastodon/filters-v1.json")]
    [InlineData("pleroma/filters-v1.json")]
    public void TheLegacyFilters_RoundTrip(string fixture) =>
        AssertRoundTrips(fixture, MastodonJsonContext.Default.IReadOnlyListLegacyFilter);

    [Fact]
    public void TheProfileAndPreferences_RoundTrip() {
        AssertRoundTrips("mastodon/profile.json", MastodonJsonContext.Default.Profile);
        AssertRoundTrips("mastodon/preferences.json", MastodonJsonContext.Default.UserPreferences);
    }

    [Fact]
    public void ThePreferences_WriteTheirColonSeparatedKeys() {
        var preferences = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/preferences.json"), MastodonJsonContext.Default.UserPreferences)!;

        using var json = JsonDocument.Parse(
            JsonSerializer.Serialize(preferences, MastodonJsonContext.Default.UserPreferences));
        var root = json.RootElement;

        root.GetProperty("posting:default:visibility").GetString().Should().Be("unlisted");
        root.GetProperty("posting:default:quote_policy").GetString().Should().Be("followers");
        root.GetProperty("reading:expand:media").GetString().Should().Be("show_all");
        root.GetProperty("reading:autoplay:gifs").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public void AContextWithItsRefresh_RoundTrips() {
        var read = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/context.json"), MastodonJsonContext.Default.StatusContext)!;
        var context = read with {
            AsyncRefresh = new() { Id = "abc", ResultCount = 2, RetryAfter = TimeSpan.FromSeconds(5) },
        };

        var first = JsonSerializer.Serialize(context, MastodonJsonContext.Default.StatusContext);
        var again = JsonSerializer.Deserialize(first, MastodonJsonContext.Default.StatusContext)!;

        again.AsyncRefresh.Should().Be(context.AsyncRefresh);
        JsonSerializer.Serialize(again, MastodonJsonContext.Default.StatusContext).Should().Be(first);
    }

    [Fact]
    public void TheInstanceMethodsModels_RoundTrip() {
        AssertRoundTrips("mastodon/custom-emojis.json", MastodonJsonContext.Default.IReadOnlyListCustomEmoji);
        AssertRoundTrips("mastodon/rules.json", MastodonJsonContext.Default.IReadOnlyListInstanceRule);
        AssertRoundTrips("mastodon/domain-blocks.json", MastodonJsonContext.Default.IReadOnlyListDomainBlock);
        AssertRoundTrips("mastodon/activity.json", MastodonJsonContext.Default.IReadOnlyListInstanceActivity);
        AssertRoundTrips("mastodon/languages.json", MastodonJsonContext.Default.IReadOnlyListInstanceLanguage);
        AssertRoundTrips("mastodon/peers.json", MastodonJsonContext.Default.IReadOnlyListString);
        AssertRoundTrips("mastodon/extended-description.json", MastodonJsonContext.Default.ExtendedDescription);
        AssertRoundTrips("mastodon/privacy-policy.json", MastodonJsonContext.Default.PrivacyPolicy);
        AssertRoundTrips("mastodon/terms-of-service.json", MastodonJsonContext.Default.TermsOfService);
        AssertRoundTrips("mastodon/oembed.json", MastodonJsonContext.Default.OEmbed);
    }

    [Fact]
    public void TheInstance_WritesItsSpecialWireNames() {
        var instance = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/instance-v2.json"), MastodonJsonContext.Default.Instance)!;

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(instance, MastodonJsonContext.Default.Instance));
        var root = json.RootElement;

        root.GetProperty("thumbnail").GetProperty("versions").GetProperty("@2x").GetString().Should().EndWith("t1.png");
        root.GetProperty("registrations").GetProperty("oauth").GetBoolean().Should().BeTrue();
        root.GetProperty("configuration").GetProperty("urls").GetProperty("privacy_policy").GetString()
            .Should().EndWith("/privacy-policy");
    }

    [Fact]
    public void AConversation_RoundTrips() =>
        AssertRoundTrips("mastodon/conversation.json", MastodonJsonContext.Default.Conversation);

    [Fact]
    public void AListOfConversations_RoundTrips() =>
        AssertRoundTrips("mastodon/conversations.json", MastodonJsonContext.Default.IReadOnlyListConversation);

    [Fact]
    public void TheMarkers_RoundTrip() =>
        AssertRoundTrips("mastodon/markers.json", MastodonJsonContext.Default.TimelineMarkers);

    [Fact]
    public void AMarker_WritesItsWireNames() {
        var markers = JsonSerializer.Deserialize(
            Fixture.Read("mastodon/markers.json"), MastodonJsonContext.Default.TimelineMarkers)!;

        using var json = JsonDocument.Parse(
            JsonSerializer.Serialize(markers, MastodonJsonContext.Default.TimelineMarkers));
        var home = json.RootElement.GetProperty("home");

        home.GetProperty("last_read_id").GetString().Should().Be("113598300000000003");
        home.GetProperty("version").GetInt32().Should().Be(412);
        home.GetProperty("updated_at").GetString().Should().Be("2026-12-04T11:12:30+00:00");
    }

    [Fact]
    public void TheSerializedForm_UsesTheWireNames() {
        var status = JsonSerializer.Deserialize(Fixture.Read("mastodon/status.json"), MastodonJsonContext.Default.Status)!;

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(status, MastodonJsonContext.Default.Status));
        var root = json.RootElement;

        root.GetProperty("spoiler_text").GetString().Should().Be("Hot drinks");
        root.GetProperty("favourites_count").GetInt32().Should().Be(14);
        root.GetProperty("favourited").GetBoolean().Should().BeTrue();
        root.GetProperty("in_reply_to_account_id").GetString().Should().Be("109302436954721990");
        root.GetProperty("visibility").GetString().Should().Be("unlisted");
        root.GetProperty("created_at").GetString().Should().Be("2026-12-03T14:22:05.123+00:00");
    }

    private static void AssertRoundTrips<T>(string fixture, JsonTypeInfo<T> typeInfo) =>
        AssertJsonRoundTrips(Fixture.Read(fixture), typeInfo, fixture);

    private static void AssertRoundTrips<T>(
        JsonElement json, JsonTypeInfo<T> typeInfo, [CallerArgumentExpression(nameof(json))] string source = "") =>
        AssertJsonRoundTrips(json.GetRawText(), typeInfo, source);

    // The second serialization equals the first, and the first keeps every member of the fixture,
    // except those IgnoredMembers names: a member lost on reading (one the model lacks, or reads
    // under another name) is missing from both serializations, which the first check cannot see.
    private static void AssertJsonRoundTrips<T>(
        string json, JsonTypeInfo<T> typeInfo, [CallerArgumentExpression(nameof(json))] string source = "") {
        var first = JsonSerializer.Serialize(JsonSerializer.Deserialize(json, typeInfo)!, typeInfo);
        var second = JsonSerializer.Serialize(JsonSerializer.Deserialize(first, typeInfo)!, typeInfo);

        second.Should().Be(first);

        var ignored = IgnoredMembers.GetValueOrDefault(source, []);
        var lost = MemberPaths(json).Except(MemberPaths(first))
            .Where(path => !ignored.Any(prefix => path == prefix
                || path.StartsWith(prefix + ".", StringComparison.Ordinal)
                || path.StartsWith(prefix + "[", StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal)
            .ToList();

        lost.Should().BeEmpty($"every member of {source} is read and written again, or named in IgnoredMembers");
    }

    // Every member path in a JSON text, with array items as [] ("$.media_attachments[].id").
    private static HashSet<string> MemberPaths(string json) {
        using var document = JsonDocument.Parse(json);
        var paths = new HashSet<string>(StringComparer.Ordinal);
        Collect(document.RootElement, "$", paths);

        return paths;

        static void Collect(JsonElement element, string path, HashSet<string> paths) {
            if (element.ValueKind == JsonValueKind.Object) {
                foreach (var member in element.EnumerateObject()) {
                    var memberPath = path + "." + member.Name;
                    paths.Add(memberPath);
                    Collect(member.Value, memberPath, paths);
                }
            } else if (element.ValueKind == JsonValueKind.Array) {
                foreach (var item in element.EnumerateArray()) {
                    Collect(item, path + "[]", paths);
                }
            }
        }
    }

    // A fixture that holds a wrapped answer ({"collection": …}) round-trips the entity inside it,
    // since the wrapper stays inside the client.
    private static JsonElement Unwrap(string fixture, string member) {
        using var document = JsonDocument.Parse(Fixture.Read(fixture));

        return document.RootElement.GetProperty(member).Clone();
    }
}
