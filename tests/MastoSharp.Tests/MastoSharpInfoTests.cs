namespace Oire.MastoSharp.Tests;

public class MastoSharpInfoTests {
    [Fact]
    public void Version_IsNotEmpty() => MastoSharpInfo.Version.Should().NotBeNullOrWhiteSpace();

    [Fact]
    public void UserAgent_StartsWithTheProductName() =>
        MastoSharpInfo.UserAgent.Should().StartWith("Oire.MastoSharp/");

    [Fact]
    public void UserAgent_CarriesTheVersionWithoutBuildMetadata() {
        var version = MastoSharpInfo.Version.Split('+')[0];

        MastoSharpInfo.UserAgent.Should().Be($"Oire.MastoSharp/{version}");
    }

    [Fact]
    public void UserAgent_HasNoBuildMetadata() => MastoSharpInfo.UserAgent.Should().NotContain("+");

    // A local build may carry no build metadata at all, so the stripping is checked directly too.
    [Theory]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("1.0.0+abc1234", "1.0.0")]
    [InlineData("1.1.0-feature.3+abc1234", "1.1.0-feature.3")]
    public void WithoutBuildMetadata_DropsEverythingFromThePlus(string version, string expected) =>
        MastoSharpInfo.WithoutBuildMetadata(version).Should().Be(expected);
}
