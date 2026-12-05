using System.Text.Json;
using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Tests.Models;

public class OpenEnumTests {
    public static TheoryData<string> KnownStatusVisibilities => ["public", "unlisted", "private", "direct"];

    [Theory]
    [MemberData(nameof(KnownStatusVisibilities))]
    public void EachKnownVisibility_ReadsAsItsKnownValue(string value) {
        StatusVisibility[] known = [
            StatusVisibility.Public, StatusVisibility.Unlisted, StatusVisibility.Private, StatusVisibility.Direct,
        ];

        var read = JsonSerializer.Deserialize($"\"{value}\"", MastodonJsonContext.Default.StatusVisibility);

        known.Should().Contain(read);
        read.ToString().Should().Be(value);
    }

    [Fact]
    public void TheKnownValues_HaveTheirWireStrings() {
        MediaType.Unknown.Value.Should().Be("unknown");
        MediaType.Image.Value.Should().Be("image");
        MediaType.Gifv.Value.Should().Be("gifv");
        MediaType.Video.Value.Should().Be("video");
        MediaType.Audio.Value.Should().Be("audio");
        QuoteState.Pending.Value.Should().Be("pending");
        QuoteState.Accepted.Value.Should().Be("accepted");
        QuoteState.Rejected.Value.Should().Be("rejected");
        QuoteState.Revoked.Value.Should().Be("revoked");
        QuoteState.Deleted.Value.Should().Be("deleted");
        QuoteState.Unauthorized.Value.Should().Be("unauthorized");
        QuoteState.BlockedAccount.Value.Should().Be("blocked_account");
        QuoteState.BlockedDomain.Value.Should().Be("blocked_domain");
        QuoteState.MutedAccount.Value.Should().Be("muted_account");
        QuoteApprovalPolicy.Public.Value.Should().Be("public");
        QuoteApprovalPolicy.Followers.Value.Should().Be("followers");
        QuoteApprovalPolicy.Nobody.Value.Should().Be("nobody");
        ListRepliesPolicy.Followed.Value.Should().Be("followed");
        ListRepliesPolicy.List.Value.Should().Be("list");
        ListRepliesPolicy.None.Value.Should().Be("none");
        FilterContext.Home.Value.Should().Be("home");
        FilterContext.Notifications.Value.Should().Be("notifications");
        FilterContext.Public.Value.Should().Be("public");
        FilterContext.Thread.Value.Should().Be("thread");
        FilterContext.Account.Value.Should().Be("account");
        FilterAction.Warn.Value.Should().Be("warn");
        FilterAction.Hide.Value.Should().Be("hide");
        FilterAction.Blur.Value.Should().Be("blur");
        PreviewCardType.Link.Value.Should().Be("link");
        PreviewCardType.Photo.Value.Should().Be("photo");
        PreviewCardType.Video.Value.Should().Be("video");
        PreviewCardType.Rich.Value.Should().Be("rich");
        ApprovalAudience.Public.Value.Should().Be("public");
        ApprovalAudience.Followers.Value.Should().Be("followers");
        ApprovalAudience.Following.Value.Should().Be("following");
        ApprovalAudience.UnsupportedPolicy.Value.Should().Be("unsupported_policy");
        ApprovalOutcome.Automatic.Value.Should().Be("automatic");
        ApprovalOutcome.Manual.Value.Should().Be("manual");
        ApprovalOutcome.Denied.Value.Should().Be("denied");
        ApprovalOutcome.Unknown.Value.Should().Be("unknown");
        ApprovalOutcome.Missing.Value.Should().Be("missing");
    }

    [Fact]
    public void TheNotificationEnums_HaveTheirWireStrings() {
        NotificationType.Mention.Value.Should().Be("mention");
        NotificationType.Status.Value.Should().Be("status");
        NotificationType.Reblog.Value.Should().Be("reblog");
        NotificationType.Follow.Value.Should().Be("follow");
        NotificationType.FollowRequest.Value.Should().Be("follow_request");
        NotificationType.Favorite.Value.Should().Be(WireNames.FavoriteNotificationType);
        NotificationType.Poll.Value.Should().Be("poll");
        NotificationType.Update.Value.Should().Be("update");
        NotificationType.AdminSignUp.Value.Should().Be("admin.sign_up");
        NotificationType.AdminReport.Value.Should().Be("admin.report");
        NotificationType.SeveredRelationships.Value.Should().Be("severed_relationships");
        NotificationType.ModerationWarning.Value.Should().Be("moderation_warning");
        NotificationType.Quote.Value.Should().Be("quote");
        NotificationType.QuotedUpdate.Value.Should().Be("quoted_update");
        NotificationType.AddedToCollection.Value.Should().Be("added_to_collection");
        NotificationType.CollectionUpdate.Value.Should().Be("collection_update");
        NotificationType.PleromaEmojiReaction.Value.Should().Be("pleroma:emoji_reaction");
        NotificationType.EmojiReaction.Value.Should().Be("emoji_reaction");
        ReportCategory.Spam.Value.Should().Be("spam");
        ReportCategory.Legal.Value.Should().Be("legal");
        ReportCategory.Violation.Value.Should().Be("violation");
        ReportCategory.Other.Value.Should().Be("other");
        AdminAccountAction.None.Value.Should().Be("none");
        AdminAccountAction.Sensitive.Value.Should().Be("sensitive");
        AdminAccountAction.Disable.Value.Should().Be("disable");
        AdminAccountAction.Silence.Value.Should().Be("silence");
        AdminAccountAction.Suspend.Value.Should().Be("suspend");
        AdminAccountOrigin.Local.Value.Should().Be("local");
        AdminAccountOrigin.Remote.Value.Should().Be("remote");
        AdminAccountStatus.Active.Value.Should().Be("active");
        AdminAccountStatus.Pending.Value.Should().Be("pending");
        AdminAccountStatus.Disabled.Value.Should().Be("disabled");
        AdminAccountStatus.Silenced.Value.Should().Be("silenced");
        AdminAccountStatus.Suspended.Value.Should().Be("suspended");
        AdminAccountPermissions.Staff.Value.Should().Be("staff");
        RelationshipSeveranceEventType.DomainBlock.Value.Should().Be("domain_block");
        RelationshipSeveranceEventType.UserDomainBlock.Value.Should().Be("user_domain_block");
        RelationshipSeveranceEventType.AccountSuspension.Value.Should().Be("account_suspension");
        AccountWarningAction.None.Value.Should().Be("none");
        AccountWarningAction.Disable.Value.Should().Be("disable");
        AccountWarningAction.MarkStatusesAsSensitive.Value.Should().Be("mark_statuses_as_sensitive");
        AccountWarningAction.DeleteStatuses.Value.Should().Be("delete_statuses");
        AccountWarningAction.Sensitive.Value.Should().Be("sensitive");
        AccountWarningAction.Silence.Value.Should().Be("silence");
        AccountWarningAction.Suspend.Value.Should().Be("suspend");
        AppealState.Approved.Value.Should().Be("approved");
        AppealState.Rejected.Value.Should().Be("rejected");
        AppealState.Pending.Value.Should().Be("pending");
    }

    [Fact]
    public void AnUnknownNotificationType_IsKept_AndRoundTrips() {
        var unknown = JsonSerializer.Deserialize(
            "\"birthday_reminder\"", MastodonJsonContext.Default.NotificationType);

        unknown.Value.Should().Be("birthday_reminder");
        unknown.Should().NotBe(NotificationType.Mention);
        JsonSerializer.Serialize(unknown, MastodonJsonContext.Default.NotificationType)
            .Should().Be("\"birthday_reminder\"");
    }

    [Fact]
    public void AnUnknownValue_IsKept_IsUnequalToEveryKnownOne_AndRoundTrips() {
        var local = JsonSerializer.Deserialize("\"local\"", MastodonJsonContext.Default.StatusVisibility);

        local.Value.Should().Be("local");
        local.Should().NotBe(StatusVisibility.Public);
        local.Should().NotBe(StatusVisibility.Unlisted);
        local.Should().NotBe(StatusVisibility.Private);
        local.Should().NotBe(StatusVisibility.Direct);
        local.Should().Be(new StatusVisibility("local"));
        JsonSerializer.Serialize(local, MastodonJsonContext.Default.StatusVisibility).Should().Be("\"local\"");
    }

    [Fact]
    public void Null_ReadsAsTheDefault_WhoseValueIsNull() {
        var none = JsonSerializer.Deserialize("null", MastodonJsonContext.Default.MediaType);

        none.Value.Should().BeNull();
        none.ToString().Should().BeEmpty();
        JsonSerializer.Serialize(none, MastodonJsonContext.Default.MediaType).Should().Be("null");
    }

    [Theory]
    [InlineData("accepted", true)]
    [InlineData("blocked_account", true)]
    [InlineData("blocked_domain", true)]
    [InlineData("muted_account", true)]
    [InlineData("pending", false)]
    [InlineData("rejected", false)]
    [InlineData("revoked", false)]
    [InlineData("deleted", false)]
    [InlineData("unauthorized", false)]
    [InlineData("from_the_future", false)]
    public void QuoteState_IsDisplayable_OnlyForTheStatesThatShowTheQuote(string value, bool displayable) =>
        new QuoteState(value).IsDisplayable.Should().Be(displayable);

    [Fact]
    public void ADefaultQuoteState_IsNotDisplayable() => default(QuoteState).IsDisplayable.Should().BeFalse();
}
