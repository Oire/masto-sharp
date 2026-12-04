using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Tests.Streaming;

public class ReconnectBackoffTests {
    [Fact]
    public void TheDelays_DoubleFromOneSecond_UpToTheMaximum_WithinTwentyPercent() {
        var backoff = new ReconnectBackoff(TimeSpan.FromSeconds(60), new Random(42));
        double[] expected = [1, 2, 4, 8, 16, 32, 60, 60, 60];

        foreach (var seconds in expected) {
            var delay = backoff.Next().TotalSeconds;

            delay.Should().BeInRange(seconds * 0.8, Math.Min(seconds * 1.2, 60));
        }
    }

    [Fact]
    public void TheJitter_VariesTheDelays_AndNeverExceedsTheMaximum() {
        var backoff = new ReconnectBackoff(TimeSpan.FromSeconds(10), new Random(7));
        var delays = Enumerable.Range(0, 50).Select(_ => backoff.Next().TotalSeconds).ToList();

        delays.Skip(5).Should().OnlyContain(delay => delay >= 8 && delay <= 10);
        delays.Skip(5).Distinct().Should().HaveCountGreaterThan(1);
    }

    [Fact]
    public void ASeededRandom_GivesTheSameSequence() {
        var first = new ReconnectBackoff(TimeSpan.FromSeconds(60), new Random(3));
        var second = new ReconnectBackoff(TimeSpan.FromSeconds(60), new Random(3));

        Enumerable.Range(0, 8).Select(_ => first.Next())
            .Should().Equal(Enumerable.Range(0, 8).Select(_ => second.Next()));
    }

    [Fact]
    public void Reset_StartsAgainFromOneSecond() {
        var backoff = new ReconnectBackoff(TimeSpan.FromSeconds(60), new Random(1));

        for (var i = 0; i < 5; i++) {
            backoff.Next();
        }

        backoff.Reset();

        backoff.Next().TotalSeconds.Should().BeInRange(0.8, 1.2);
        backoff.Next().TotalSeconds.Should().BeInRange(1.6, 2.4);
    }
}
