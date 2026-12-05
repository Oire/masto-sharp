using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Models;

public class AccountParsingTests {
    [Fact]
    public void TheMastodonAccount_ReadsEveryField() {
        var account = Read("mastodon/account.json");

        account.Id.Should().Be("109302436954721982");
        account.Username.Should().Be("alice");
        account.Acct.Should().Be("alice");
        account.Url.Should().Be("https://example.com/@alice");
        account.Uri.Should().Be("https://example.com/users/alice");
        account.DisplayName.Should().Be("Alice :wave:");
        account.Note.Should().Be("<p>Writes about tea and trains.</p>");
        account.Avatar.Should().Be("https://files.example.com/accounts/avatars/alice/original/a1.png");
        account.AvatarStatic.Should().Be("https://files.example.com/accounts/avatars/alice/static/a1.png");
        account.AvatarDescription.Should().Be("A teapot drawn in ink");
        account.Header.Should().Be("https://files.example.com/accounts/headers/alice/original/h1.jpg");
        account.HeaderStatic.Should().Be("https://files.example.com/accounts/headers/alice/static/h1.jpg");
        account.HeaderDescription.Should().Be("A railway viaduct at dusk");
        account.Locked.Should().BeFalse();
        account.Bot.Should().BeFalse();
        account.Group.Should().BeFalse();
        account.Discoverable.Should().BeTrue();
        account.Indexable.Should().BeTrue();
        account.Noindex.Should().BeFalse();
        account.Memorial.Should().BeTrue();
        account.Suspended.Should().BeTrue();
        account.Limited.Should().BeTrue();
        account.CreatedAt.Should().Be(new DateTimeOffset(2022, 11, 7, 0, 0, 0, TimeSpan.Zero));
        account.LastStatusAt.Should().Be(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
        account.StatusesCount.Should().Be(1234);
        account.FollowersCount.Should().Be(567);
        account.FollowingCount.Should().Be(89);
        account.HideCollections.Should().BeFalse();
        account.ShowMedia.Should().BeTrue();
        account.ShowMediaReplies.Should().BeFalse();
        account.ShowFeatured.Should().BeTrue();
        account.InvalidHandle.Should().BeTrue();

        account.Fields.Should().HaveCount(2);
        account.Fields[0].Name.Should().Be("Website");
        account.Fields[0].Value.Should().StartWith("<a href=\"https://alice.example.com\"");
        account.Fields[0].VerifiedAt.Should().Be(new DateTimeOffset(2026, 11, 2, 9, 15, 30, TimeSpan.Zero));
        account.Fields[1].Name.Should().Be("Pronouns");
        account.Fields[1].Value.Should().Be("she/her");
        account.Fields[1].VerifiedAt.Should().BeNull();

        var emoji = account.Emojis.Should().ContainSingle().Subject;
        emoji.Shortcode.Should().Be("wave");
        emoji.Url.Should().Be("https://files.example.com/custom_emojis/images/wave/original/wave.png");
        emoji.StaticUrl.Should().Be("https://files.example.com/custom_emojis/images/wave/static/wave.png");
        emoji.VisibleInPicker.Should().BeTrue();
        emoji.Category.Should().Be("Gestures");

        var role = account.Roles.Should().ContainSingle().Subject;
        role.Id.Should().Be("3");
        role.Name.Should().Be("Moderator");
        role.Color.Should().Be("#ff3838");

        var approval = account.FeatureApproval!;
        approval.Automatic.Should().Equal(ApprovalAudience.Followers);
        approval.Manual.Should().Equal(ApprovalAudience.Public, new ApprovalAudience("everyone_else"));
        approval.CurrentUser.Should().Be(ApprovalOutcome.Manual);
    }

    [Fact]
    public void AMovedAccount_ReadsAsAnAccount_WithItsNullsAndMissingFields() {
        var moved = Read("mastodon/account.json").Moved!;

        moved.Acct.Should().Be("alice2@example.org");
        moved.Locked.Should().BeTrue();
        moved.Discoverable.Should().BeNull();
        moved.LastStatusAt.Should().BeNull();
        moved.Roles.Should().BeEmpty();
        moved.AvatarDescription.Should().BeNull();
        moved.Indexable.Should().BeNull();
        moved.ShowMedia.Should().BeNull();
        moved.FeatureApproval.Should().BeNull();
        moved.Moved.Should().BeNull();
        moved.Memorial.Should().BeFalse();
        moved.InvalidHandle.Should().BeFalse();
    }

    private static Account Read(string fixture) =>
        JsonSerializer.Deserialize(Fixture.Read(fixture), MastodonJsonContext.Default.Account)!;
}
