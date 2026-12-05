using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Tests.Http;

public class QueryBuilderTests {
    [Fact]
    public void AnEmptyBuilder_WritesNothing() {
        var query = new QueryBuilder().Add("MaxId", (string?)null).AddArray("Types", null);

        query.IsEmpty.Should().BeTrue();
        query.ToString().Should().BeEmpty();
    }

    [Fact]
    public void Values_AreEscaped() =>
        new QueryBuilder().Add("Q", "a b&c=d/é").AddArray("Types", ["x y"]).ToString()
            .Should().Be("q=a%20b%26c%3Dd%2F%C3%A9&types[]=x%20y");

    [Fact]
    public void Booleans_AreLowercase() =>
        new QueryBuilder().Add("Local", true).Add("Remote", false).ToString().Should().Be("local=true&remote=false");
}
