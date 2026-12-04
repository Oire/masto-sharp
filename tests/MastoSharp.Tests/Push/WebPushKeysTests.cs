using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Push;

public class WebPushKeysTests {
    [Fact]
    public void Create_MakesAP256PublicKey_AndA16ByteSecret_AsBase64Url() {
        var keys = WebPushKeys.Create();

        var publicKey = Base64Url.DecodeFromChars(keys.PublicKey);
        publicKey.Should().HaveCount(65);
        publicKey[0].Should().Be(0x04);
        Base64Url.DecodeFromChars(keys.AuthSecret).Should().HaveCount(16);
        keys.PublicKey.Should().NotContainAny("+", "/", "=");
        keys.AuthSecret.Should().NotContainAny("+", "/", "=");
    }

    [Fact]
    public void Create_MakesNewKeysEachTime() {
        var first = WebPushKeys.Create();
        var second = WebPushKeys.Create();

        second.PublicKey.Should().NotBe(first.PublicKey);
        second.AuthSecret.Should().NotBe(first.AuthSecret);
    }

    [Fact]
    public void ExportedKeys_ImportBack_AndStillDecrypt() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptStandard(
            keys, sender, new byte[16], Encoding.UTF8.GetBytes("""{"notification_id":"7","title":"t","body":"b"}"""));

        var imported = WebPushKeys.Import(keys.Export());

        imported.PublicKey.Should().Be(keys.PublicKey);
        imported.AuthSecret.Should().Be(keys.AuthSecret);
        imported.Export().Should().Be(keys.Export());
        WebPushDecryptor.Decrypt(imported, body, "aes128gcm", null, null).NotificationId.Should().Be("7");
    }

    [Fact]
    public void ToString_ShowsNeitherThePrivateKeyNorTheSecret() {
        var keys = WebPushKeys.Create();
        var privateKey = keys.Export().Split('.')[1];

        var text = keys.ToString();

        text.Should().Contain(keys.PublicKey).And.NotContain(privateKey).And.NotContain(keys.AuthSecret);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not keys")]
    [InlineData("a.b")]
    [InlineData("a.b.c.d")]
    public void Import_RefusesTextExportDidNotWrite(string exported) {
        var act = () => WebPushKeys.Import(exported);

        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Import_RefusesKeysOfTheWrongLengths_WithoutShowingThem() {
        var keys = WebPushKeys.Create();
        var parts = keys.Export().Split('.');
        var truncated = $"{parts[0]}.{parts[1][..20]}.{parts[2]}";

        var act = () => WebPushKeys.Import(truncated);

        act.Should().Throw<FormatException>().Which.Message.Should().NotContain(parts[1][..20]).And.NotContain(parts[2]);
    }

    [Fact]
    public void Import_RefusesNull() {
        var act = () => WebPushKeys.Import(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("exported");
    }
}
