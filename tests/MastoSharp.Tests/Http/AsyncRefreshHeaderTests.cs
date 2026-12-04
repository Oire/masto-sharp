using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Tests.Http;

public class AsyncRefreshHeaderTests {
    [Fact]
    public void Parse_ReadsEveryKey() {
        var refresh = AsyncRefreshHeader.Parse("id=\"abc--123\", retry=7, result_count=0")!;

        refresh.Id.Should().Be("abc--123");
        refresh.RetryAfter.Should().Be(TimeSpan.FromSeconds(7));
        refresh.ResultCount.Should().Be(0);
    }

    [Fact]
    public void Parse_WithoutAResultCount_LeavesItNull() {
        var refresh = AsyncRefreshHeader.Parse("id=\"abc\", retry=5")!;

        refresh.ResultCount.Should().BeNull();
        refresh.RetryAfter.Should().Be(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Parse_ReadsAnUnquotedId_AQuotedComma_AndKeysInAnyOrder() {
        AsyncRefreshHeader.Parse("retry=3,id=abc")!.Id.Should().Be("abc");
        AsyncRefreshHeader.Parse("id=\"a,b\", retry=3")!.Id.Should().Be("a,b");
    }

    [Theory]
    [InlineData("")]
    [InlineData("retry=5")]
    [InlineData("id=\"\", retry=5")]
    [InlineData("garbage")]
    public void Parse_WithoutAnId_IsNull(string value) => AsyncRefreshHeader.Parse(value).Should().BeNull();

    [Fact]
    public void Parse_IgnoresAValueThatIsNotANumber() {
        var refresh = AsyncRefreshHeader.Parse("id=\"abc\", retry=soon, result_count=x")!;

        refresh.RetryAfter.Should().BeNull();
        refresh.ResultCount.Should().BeNull();
    }
}
