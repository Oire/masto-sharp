using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Tests.Json;

public class UnixTimeConverterTests {
    private static readonly DateTimeOffset Time = new(2026, 12, 4, 10, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("1796380200")]
    [InlineData("\"1796380200\"")]
    public void ATime_ReadsAsThatTime(string json) {
        Read(new UnixTimeConverter(), json).Should().Be(Time);
        Read(new UnixTimeNeverConverter(), json).Should().Be(Time);
    }

    [Fact]
    public void Zero_IsTheEpoch_ButNeverInTheNeverVariant() {
        Read(new UnixTimeConverter(), "0").Should().Be(DateTimeOffset.UnixEpoch);
        Read(new UnixTimeNeverConverter(), "0").Should().BeNull();
    }

    [Fact]
    public void Null_ReadsAsNull() {
        Read(new UnixTimeConverter(), "null").Should().BeNull();
        Read(new UnixTimeNeverConverter(), "null").Should().BeNull();
    }

    [Theory]
    [InlineData("\"soon\"")]
    [InlineData("true")]
    [InlineData("1.5")]
    [InlineData("1700000000000000")]
    [InlineData("\"99999999999999\"")]
    public void AnythingElse_IsAJsonError(string json) {
        var act = () => Read(new UnixTimeConverter(), json);
        var never = () => Read(new UnixTimeNeverConverter(), json);

        act.Should().Throw<JsonException>();
        never.Should().Throw<JsonException>();
    }

    [Fact]
    public void ATime_WritesAsSeconds() {
        Write(new UnixTimeConverter(), Time).Should().Be("1796380200");
        Write(new UnixTimeNeverConverter(), Time).Should().Be("1796380200");
    }

    [Fact]
    public void Null_WritesAsNull_OrAsZeroInTheNeverVariant() {
        Write(new UnixTimeConverter(), null).Should().Be("null");
        Write(new UnixTimeNeverConverter(), null).Should().Be("0");
    }

    private static DateTimeOffset? Read(JsonConverter<DateTimeOffset?> converter, string json) {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        reader.Read();

        return converter.Read(ref reader, typeof(DateTimeOffset?), JsonSerializerOptions.Default);
    }

    private static string Write(JsonConverter<DateTimeOffset?> converter, DateTimeOffset? value) {
        using var stream = new MemoryStream();

        using (var writer = new Utf8JsonWriter(stream)) {
            converter.Write(writer, value, JsonSerializerOptions.Default);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
