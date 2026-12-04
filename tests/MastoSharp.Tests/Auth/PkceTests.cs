using Oire.MastoSharp.Auth;

namespace Oire.MastoSharp.Tests.Auth;

public class PkceTests {
    [Fact]
    public void TheChallenge_OfRfc7636sExampleVerifier_IsRfc7636sExampleChallenge() =>
        Pkce.CreateChallenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk")
            .Should().Be("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM");

    [Fact]
    public void AVerifier_Is64UnreservedCharacters_AndRandom() {
        var first = Pkce.CreateVerifier();
        var second = Pkce.CreateVerifier();

        first.Should().HaveLength(64).And.MatchRegex("^[A-Za-z0-9_-]+$");
        second.Should().NotBe(first);
    }

    [Fact]
    public void AState_Is32RandomBytesInBase64Url() {
        var state = Pkce.CreateState();

        state.Should().HaveLength(43).And.MatchRegex("^[A-Za-z0-9_-]+$");
        Pkce.CreateState().Should().NotBe(state);
    }
}
