using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Tests.Servers;

public class ServerVersionTests {
    [Theory]
    // Mastodon, its prereleases, glitch-soc and Hometown.
    [InlineData("5.0.0", 5, 0, 0, null, null, null)]
    [InlineData("4.6.3", 4, 6, 3, null, null, null)]
    [InlineData("5.0.0-rc.3", 5, 0, 0, "rc.3", null, null)]
    [InlineData("4.6.0-beta.1", 4, 6, 0, "beta.1", null, null)]
    [InlineData("4.5.0-nightly.2026-05-01", 4, 5, 0, "nightly.2026-05-01", null, null)]
    [InlineData("5.0.0+glitch", 5, 0, 0, null, null, "glitch")]
    [InlineData("4.4.10+hometown-1.1.2", 4, 4, 10, null, null, "hometown-1.1.2")]
    // GoToSocial.
    [InlineData("0.20.1", 0, 20, 1, null, null, null)]
    [InlineData("0.20.1+git-abc1234", 0, 20, 1, null, null, "git-abc1234")]
    [InlineData("0.20.1 git-abc1234", 0, 20, 1, null, null, "git-abc1234")]
    // Akkoma and Pleroma, with their git-describe builds.
    [InlineData("3.15.2", 3, 15, 2, null, null, null)]
    [InlineData("3.15.2-0-gabc1234", 3, 15, 2, null, 0, "gabc1234")]
    [InlineData("3.15.2-12-gabc1234-develop", 3, 15, 2, null, 12, "gabc1234-develop")]
    [InlineData("2.7.0", 2, 7, 0, null, null, null)]
    [InlineData("2.7.0-123-gabc1234-develop", 2, 7, 0, null, 123, "gabc1234-develop")]
    // Akkoma's and Pleroma's instance document: the version after "compatible;".
    [InlineData("2.7.2 (compatible; Akkoma 3.15.2)", 3, 15, 2, null, null, null)]
    [InlineData("2.7.2 (compatible; Pleroma 2.7.0-123-gabc1234-develop)", 2, 7, 0, null, 123, "gabc1234-develop")]
    // Sharkey's and Mitra's, the first with a note after its version.
    [InlineData("3.0.0 (compatible; Sharkey 2025.4.8; like Akkoma)", 2025, 4, 8, null, null, null)]
    [InlineData("3.0.0 (compatible; Sharkey 2024.11.1)", 2024, 11, 1, null, null, null)]
    [InlineData("4.0.0 (compatible; Mitra 2.0.0)", 2, 0, 0, null, null, null)]
    // The other servers' fixtures: calendar versions, two numbers, a prerelease without a dot.
    [InlineData("2024.12", 2024, 12, 0, null, null, null)]
    [InlineData("4.12.0", 4, 12, 0, null, null, null)]
    [InlineData("2025.1-beta6", 2025, 1, 0, "beta6", null, null)]
    [InlineData("2025.4.3", 2025, 4, 3, null, null, null)]
    [InlineData("0.12.6", 0, 12, 6, null, null, null)]
    [InlineData("0.1", 0, 1, 0, null, null, null)]
    [InlineData("v1.2.3", 1, 2, 3, null, null, null)]
    public void TryParse_ReadsEveryFormat(
        string text, int major, int minor, int patch, string? prerelease, int? commits, string? build) {
        ServerVersion.TryParse(text, out var version).Should().BeTrue();

        version!.Major.Should().Be(major);
        version.Minor.Should().Be(minor);
        version.Patch.Should().Be(patch);
        version.Prerelease.Should().Be(prerelease);
        version.CommitsSinceRelease.Should().Be(commits);
        version.Build.Should().Be(build);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown")]
    [InlineData("1.2.3.4")]
    [InlineData("1..2")]
    [InlineData("1.2.3-")]
    [InlineData("-1.2.3")]
    public void TryParse_RefusesWhatIsNotAVersion(string? text) {
        ServerVersion.TryParse(text, out var version).Should().BeFalse();
        version.Should().BeNull();
    }

    [Theory]
    [InlineData("5.0.0", "5.0.0")]
    [InlineData("5.0.0-rc.3", "5.0.0-rc.3")]
    [InlineData("5.0.0+glitch", "5.0.0+glitch")]
    [InlineData("3.15.2-12-gabc1234-develop", "3.15.2-12-gabc1234-develop")]
    [InlineData("0.20.1 git-abc1234", "0.20.1+git-abc1234")]
    [InlineData("2024.12", "2024.12.0")]
    public void ToString_WritesTheParsedPartsBack(string text, string expected) {
        ServerVersion.TryParse(text, out var version).Should().BeTrue();

        version!.ToString().Should().Be(expected);
    }

    [Theory]
    [InlineData("3.15.2", "3.15.2-12-gabc1234-develop")]
    [InlineData("3.15.2-0-gabc1234", "3.15.2-12-gabc1234")]
    [InlineData("4.6.0-beta.1", "4.6.0")]
    [InlineData("4.5.0-nightly.2026-05-01", "4.5.0")]
    [InlineData("5.0.0-beta.2", "5.0.0-rc.1")]
    [InlineData("5.0.0-rc.2", "5.0.0-rc.10")]
    [InlineData("5.0.0-rc", "5.0.0-rc.1")]
    [InlineData("4.6.3", "5.0.0-beta.1")]
    [InlineData("3.15.2-12-gabc1234-develop", "3.15.3")]
    public void Versions_SortAsSemVerDoes(string lower, string higher) {
        ServerVersion.TryParse(lower, out var low).Should().BeTrue();
        ServerVersion.TryParse(higher, out var high).Should().BeTrue();

        low!.CompareTo(high).Should().BeNegative();
        high!.CompareTo(low).Should().BePositive();
        (low < high).Should().BeTrue();
        (high > low).Should().BeTrue();
        (low <= high).Should().BeTrue();
        (high >= low).Should().BeTrue();
    }

    [Fact]
    public void AGitDescribeBuildWithNoCommits_SortsWithItsRelease() {
        ServerVersion.TryParse("3.15.2-0-gabc1234", out var build).Should().BeTrue();
        ServerVersion.TryParse("3.15.2+other", out var release).Should().BeTrue();

        build!.CompareTo(release).Should().Be(0);
    }

    [Theory]
    [InlineData("4.5.0-beta.1", 4, 5, 0, true)]
    [InlineData("4.5.0-nightly.2026-05-01", 4, 5, 0, true)]
    [InlineData("3.15.2-12-gabc1234-develop", 3, 15, 2, true)]
    [InlineData("4.4.10+hometown-1.1.2", 4, 5, 0, false)]
    [InlineData("4.2.9", 4, 3, 0, false)]
    [InlineData("4.3.0", 4, 3, 0, true)]
    [InlineData("5.0.0", 4, 6, 1, true)]
    public void IsAtLeast_ComparesOnlyTheThreeNumbers(string text, int major, int minor, int patch, bool expected) {
        ServerVersion.TryParse(text, out var version).Should().BeTrue();

        version!.IsAtLeast(major, minor, patch).Should().Be(expected);
    }

    [Fact]
    public void AVersion_RoundTripsAsItsText() {
        ServerVersion.TryParse("3.15.2-12-gabc1234-develop", out var version).Should().BeTrue();

        var json = JsonSerializer.Serialize(version, MastodonJsonContext.Default.ServerVersion);

        json.Should().Be("\"3.15.2-12-gabc1234-develop\"");
        JsonSerializer.Deserialize(json, MastodonJsonContext.Default.ServerVersion).Should().Be(version!);
    }
}
