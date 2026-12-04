using System.Text;
using System.Text.Json;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Json;

public class OpenEnumConverterTests {
    private readonly OpenEnumConverter<TestOpenEnum> converter = new();

    [Fact]
    public void AKnownValue_ReadsAsTheKnownInstance() => Read("\"known\"").Should().Be(TestOpenEnum.Known);

    [Fact]
    public void AnUnknownValue_IsKept_AndRoundTrips() {
        var value = Read("\"local\"");

        value.Value.Should().Be("local");
        value.Should().NotBe(TestOpenEnum.Known);
        Write(value).Should().Be("\"local\"");
    }

    [Fact]
    public void Null_ReadsAsTheDefault_AndWritesBackAsNull() {
        var value = Read("null");

        value.Should().Be(default(TestOpenEnum));
        Write(value).Should().Be("null");
    }

    [Fact]
    public void ANumber_IsAJsonError() {
        var act = () => Read("3");

        act.Should().Throw<JsonException>();
    }

    private TestOpenEnum Read(string json) {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        reader.Read();

        return converter.Read(ref reader, typeof(TestOpenEnum), JsonSerializerOptions.Default);
    }

    private string Write(TestOpenEnum value) {
        using var stream = new MemoryStream();

        using (var writer = new Utf8JsonWriter(stream)) {
            converter.Write(writer, value, JsonSerializerOptions.Default);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
