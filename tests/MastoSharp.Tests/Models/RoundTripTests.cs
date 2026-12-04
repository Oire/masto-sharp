using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Models;

/// <summary>
/// Every model round-trips through the public <see cref="MastodonJsonContext"/>: a fixture
/// parsed, serialized, parsed again and serialized again gives the same JSON text both times.
/// Record equality is not the test, because it compares the models' lists by reference. Later
/// tasks add their fixtures here.
/// </summary>
public class RoundTripTests {
    public static TheoryData<string> StatusFixtures => [
        "mastodon/status.json",
        "mastodon/status-reblog.json",
        "mastodon/status-quote.json",
        "mastodon/status-quote-shallow.json",
        "mastodon/status-poll.json",
        "mastodon/status-media.json",
        "mastodon/status-filtered.json",
        "gotosocial/status.json",
        "akkoma/status.json",
        "pleroma/status.json",
    ];

    public static TheoryData<string> AccountFixtures => ["mastodon/account.json"];

    public static TheoryData<string> CredentialAccountFixtures => [
        "mastodon/credential-account.json",
        "mastodon/credential-account-pending.json",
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

    private static void AssertRoundTrips<T>(string fixture, JsonTypeInfo<T> typeInfo) {
        var first = JsonSerializer.Serialize(JsonSerializer.Deserialize(Fixture.Read(fixture), typeInfo)!, typeInfo);
        var second = JsonSerializer.Serialize(JsonSerializer.Deserialize(first, typeInfo)!, typeInfo);

        second.Should().Be(first);
    }
}
