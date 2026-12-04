using System.Text.Json;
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
