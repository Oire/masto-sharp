using System.Text;
using System.Text.Json;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Tests.Json;

public class FlexibleDateConverterTests {
    private readonly FlexibleDateConverter converter = new();

    [Theory]
    [InlineData("\"2026-12-03T14:22:05.123Z\"", 2026, 12, 3, 14, 22, 5, 123, 0)]
    [InlineData("\"2026-12-03T14:22:05+02:00\"", 2026, 12, 3, 14, 22, 5, 0, 2)]
    // Without an offset (Pleroma): UTC, never the reading machine's local time.
    [InlineData("\"2026-12-03T14:22:05\"", 2026, 12, 3, 14, 22, 5, 0, 0)]
    // A date alone (last_status_at): midnight UTC.
    [InlineData("\"2026-12-01\"", 2026, 12, 1, 0, 0, 0, 0, 0)]
    // Unix seconds, in a string (a hashtag's history) and as a number.
    [InlineData("\"1764806400\"", 2025, 12, 4, 0, 0, 0, 0, 0)]
    [InlineData("1764806400", 2025, 12, 4, 0, 0, 0, 0, 0)]
    public void Read_AcceptsEveryFormTheServersSend(
        string json, int year, int month, int day, int hour, int minute, int second, int millisecond, int offsetHours) {
        var time = Read(json);

        time.Should().Be(new DateTimeOffset(
            year, month, day, hour, minute, second, millisecond, TimeSpan.FromHours(offsetHours)));
        time.Offset.Should().Be(TimeSpan.FromHours(offsetHours));
    }

    [Theory]
    [InlineData("\"next tuesday\"")]
    [InlineData("true")]
    [InlineData("1.5")]
    // Out of DateTimeOffset's range: milliseconds, as a number and in a string.
    [InlineData("1700000000000000")]
    [InlineData("\"99999999999999\"")]
    [InlineData("-99999999999999")]
    public void Read_RefusesWhatIsNotATime(string json) {
        var act = () => Read(json);

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Write_GivesAnIso8601Timestamp() =>
        Write(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)).Should().Be("\"2026-12-01T00:00:00+00:00\"");

    [Fact]
    public void Null_ReadsAsNull_IntoANullableTime_ThroughTheContext() {
        var field = JsonSerializer.Deserialize(
            """{"name": "a", "value": "b", "verified_at": null}""",
            MastodonJsonContext.Default.AccountField)!;

        field.VerifiedAt.Should().BeNull();
    }

    [Fact]
    public void AnOutOfRangeTime_InAModel_IsAJsonError_ThroughTheContext() {
        var act = () => JsonSerializer.Deserialize(
            """{"id": "1", "created_at": 1700000000000000}""", MastodonJsonContext.Default.Status);

        act.Should().Throw<JsonException>();
    }

    private DateTimeOffset Read(string json) {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        reader.Read();

        return converter.Read(ref reader, typeof(DateTimeOffset), JsonSerializerOptions.Default);
    }

    private string Write(DateTimeOffset value) {
        using var stream = new MemoryStream();

        using (var writer = new Utf8JsonWriter(stream)) {
            converter.Write(writer, value, JsonSerializerOptions.Default);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
