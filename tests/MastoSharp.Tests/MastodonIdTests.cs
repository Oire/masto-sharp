namespace Oire.MastoSharp.Tests;

public class MastodonIdTests {
    [Theory]
    // Numeric IDs: a shorter one is older, whatever its digits.
    [InlineData("999999999", "1000000000", -1)]
    [InlineData("109382963389348237", "109382963389348238", -1)]
    [InlineData("110000000000000000", "109999999999999999", 1)]
    [InlineData("42", "42", 0)]
    // GoToSocial's ULIDs and Pleroma's flake IDs: ordinal.
    [InlineData("01HQ3Z8XKQ8M4V0Y6Z5C2B1A9D", "01HQ3Z9QT2W5R7N3K8J6H4G2F0", -1)]
    [InlineData("AdXF8sXQbVRh2CsJV2", "AdXF8sXQbVRh2CsJV1", 1)]
    // A numeric ID beside another kind: ordinal.
    [InlineData("9", "01HQ3Z8XKQ8M4V0Y6Z5C2B1A9D", 1)]
    [InlineData("123", "12a", -1)]
    // Null before everything.
    [InlineData(null, "1", -1)]
    [InlineData("1", null, 1)]
    [InlineData(null, null, 0)]
    public void Compare_OrdersIds(string? x, string? y, int expected) {
        Math.Sign(MastodonId.Compare(x, y)).Should().Be(expected);
        Math.Sign(MastodonId.Compare(y, x)).Should().Be(-expected);
    }

    [Fact]
    public void TheComparer_SortsOldestFirst() {
        string[] ids = ["110", "9", "1000", "99"];

        ids.Order(MastodonId.Comparer).Should().Equal("9", "99", "110", "1000");
    }
}
