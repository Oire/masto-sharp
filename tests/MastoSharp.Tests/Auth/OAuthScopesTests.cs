using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Tests.Auth;

public class OAuthScopesTests {
    [Fact]
    public void ToString_IsSpaceSeparated_InTheOrderGiven_EachOnce() =>
        new OAuthScopes(OAuthScopes.Read, OAuthScopes.WriteStatuses, OAuthScopes.Read, OAuthScopes.Push)
            .ToString().Should().Be("read write:statuses push");

    [Fact]
    public void Parse_ReadsWhatToStringWrites_AndAnyWhitespace() {
        var scopes = OAuthScopes.Parse("  read\twrite  push ");

        scopes.Should().Equal("read", "write", "push");
        scopes.Count.Should().Be(3);
        scopes.Contains(OAuthScopes.Write).Should().BeTrue();
        scopes.Contains("write:media").Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_OfNothing_IsEmpty(string? text) {
        var scopes = OAuthScopes.Parse(text);

        scopes.IsEmpty.Should().BeTrue();
        scopes.ToString().Should().BeEmpty();
    }

    [Fact]
    public void TwoSets_AreEqual_InAnyOrder() {
        var first = new OAuthScopes(OAuthScopes.Read, OAuthScopes.Push);
        var second = OAuthScopes.Parse("push read");

        first.Equals(second).Should().BeTrue();
        first.Equals((object)second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
        first.Equals(new OAuthScopes(OAuthScopes.Read)).Should().BeFalse();
    }

    [Fact]
    public void AnUnknownScope_IsKept() =>
        new OAuthScopes("read:custom_thing").ToString().Should().Be("read:custom_thing");

    [Theory]
    [InlineData("")]
    [InlineData("read write")]
    public void AScopeThatIsEmptyOrHasWhitespace_IsRefused(string scope) {
        var act = () => new OAuthScopes(scope);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TheConstants_AreTheWireScopes() {
        OAuthScopes.Profile.Should().Be("profile");
        OAuthScopes.ReadStatuses.Should().Be("read:statuses");
        OAuthScopes.WriteMedia.Should().Be("write:media");
        OAuthScopes.ReadCollections.Should().Be("read:collections");
        OAuthScopes.AdminReadCanonicalEmailBlocks.Should().Be("admin:read:canonical_email_blocks");
        OAuthScopes.AdminWriteReports.Should().Be("admin:write:reports");
    }

    [Fact]
    public void TheFavoritesScopes_SpellTheWordAsTheServerDoes() {
        // The scopes spell the word the British way, as the favorites path does; WireNames holds it.
        OAuthScopes.ReadFavorites.Should().Be("read:" + WireNames.Favorites);
        OAuthScopes.WriteFavorites.Should().Be("write:" + WireNames.Favorites);
    }
}
