using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Push;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Push;

public class WebPushDecryptorTests {
    // RFC 8291, section 5 and appendix A: the receiver's keys and the message the example encrypts.
    private const string RfcReceiverPublicKey =
        "BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4";

    private const string RfcReceiverPrivateKey = "q1dXpw3UpT5VOmu_cf_v6ih07Aems3njxI-JWgLcM94";
    private const string RfcAuthSecret = "BTBZMqHH6r4Tts7J_aSIgg";

    private const string RfcMessage =
        "DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27ml"
        + "mlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A_yl95bQpu6cVPT"
        + "pK4Mqgkf1CXztLVBSt2Ks3oZwbuwXPXLWyouBWLVWGNWQexSgSxsj_Qulcy4a-fN";

    private const string RfcPlaintext = "When I grow up, I want to be a watermelon";

    private const string AccessToken = "push-token-ZZZ-secret";

    private const string NotificationJson =
        "{\"access_token\":\"" + AccessToken + "\",\"preferred_locale\":\"en\",\"notification_id\":4021,"
        + "\"notification_type\":\"mention\",\"icon\":\"https://files.example.com/avatars/bob.png\","
        + "\"title\":\"You were mentioned by Bob\",\"body\":\"@alice Lunch at noon?\"}";

    private static readonly byte[] Salt = [.. Enumerable.Range(1, 16).Select(value => (byte)value)];

    private static WebPushKeys RfcKeys => WebPushKeys.Import($"{RfcReceiverPublicKey}.{RfcReceiverPrivateKey}.{RfcAuthSecret}");

    private static byte[] RfcBody => Base64Url.DecodeFromChars(RfcMessage);

    [Theory]
    [InlineData("aes128gcm")]
    [InlineData(" AES128GCM ")]
    [InlineData(null)]
    public void TheRfc8291Example_DecryptsToItsPlaintext(string? contentEncoding) {
        var payload = WebPushDecryptor.DecryptPayload(RfcKeys, RfcBody, contentEncoding, null, null);

        Encoding.UTF8.GetString(payload).Should().Be(RfcPlaintext);
    }

    [Fact]
    public void TheRfc8291Example_IsNotANotification() {
        var act = () => WebPushDecryptor.Decrypt(RfcKeys, RfcBody, "aes128gcm", null, null);

        act.Should().Throw<WebPushDecryptionException>().WithMessage("*not a notification*");
    }

    [Fact]
    public void AStandardPush_DecryptsToItsNotification() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptStandard(keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson));

        var notification = WebPushDecryptor.Decrypt(keys, body, "aes128gcm", null, null);

        notification.NotificationId.Should().Be("4021");
        notification.NotificationType.Should().Be(NotificationType.Mention);
        notification.Title.Should().Be("You were mentioned by Bob");
        notification.Body.Should().Be("@alice Lunch at noon?");
        notification.Icon.Should().Be("https://files.example.com/avatars/bob.png");
        notification.PreferredLocale.Should().Be("en");
        notification.AccessToken.Should().Be(AccessToken);
    }

    [Fact]
    public void AStandardPush_InSeveralRecords_Decrypts() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptStandard(
            keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson), recordSize: 40);

        WebPushDecryptor.Decrypt(keys, body, "aes128gcm", null, null).Body.Should().Be("@alice Lunch at noon?");
    }

    [Fact]
    public void ADraftPush_EncryptedWithASecondKeyPair_DecryptsToItsNotification() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptDraft(
            keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson), padding: 7);
        var encryption = $"salt={Base64Url.EncodeToString(Salt)}";
        var cryptoKey = $"dh={Base64Url.EncodeToString(WebPushTestEncryptor.PublicKeyOf(sender))};p256ecdsa=BAAA";

        var notification = WebPushDecryptor.Decrypt(keys, body, "aesgcm", encryption, cryptoKey);

        notification.NotificationId.Should().Be("4021");
        notification.NotificationType.Should().Be(NotificationType.Mention);
        notification.AccessToken.Should().Be(AccessToken);
    }

    [Fact]
    public void ADraftPush_WithPaddedBase64_SeveralRecords_AndNoContentEncoding_Decrypts() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptDraft(
            keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson), recordSize: 50, padding: 3);
        var encryption = $"keyid=p256dh; salt=\"{Convert.ToBase64String(Salt)}\"; rs=50";
        var cryptoKey = $"keyid=p256dh, dh={Convert.ToBase64String(WebPushTestEncryptor.PublicKeyOf(sender))}";

        var notification = WebPushDecryptor.Decrypt(keys, body, null, encryption, cryptoKey);

        notification.Title.Should().Be("You were mentioned by Bob");
    }

    [Fact]
    public void APush_ForOtherKeys_FailsWithoutNamingAKey() {
        var otherKeys = WebPushKeys.Create();

        var act = () => WebPushDecryptor.Decrypt(otherKeys, RfcBody, "aes128gcm", null, null);

        var exception = act.Should().Throw<WebPushDecryptionException>().Which;
        exception.InnerException.Should().BeAssignableTo<CryptographicException>();
        AssertNamesNoKey(exception, otherKeys);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(70)]
    public void AStandardPush_CutShort_Fails(int cut) {
        var body = RfcBody[..^cut];

        var act = () => WebPushDecryptor.Decrypt(RfcKeys, body, "aes128gcm", null, null);

        AssertNamesNoKey(act.Should().Throw<WebPushDecryptionException>().Which, RfcKeys);
    }

    [Fact]
    public void AStandardPush_MissingItsLastRecord_Fails() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptStandard(
            keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson), recordSize: 40);
        var headerLength = 16 + 4 + 1 + 65;
        var records = (body.Length - headerLength + 39) / 40;
        var cut = body[..(headerLength + (records - 1) * 40)];

        var act = () => WebPushDecryptor.Decrypt(keys, cut, "aes128gcm", null, null);

        act.Should().Throw<WebPushDecryptionException>().WithMessage("*cut short*");
    }

    [Fact]
    public void ADraftPush_CutShort_Fails() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptDraft(keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson));
        var encryption = $"salt={Base64Url.EncodeToString(Salt)}";
        var cryptoKey = $"dh={Base64Url.EncodeToString(WebPushTestEncryptor.PublicKeyOf(sender))}";

        var act = () => WebPushDecryptor.Decrypt(keys, body.AsSpan()[..^5].ToArray(), "aesgcm", encryption, cryptoKey);

        AssertNamesNoKey(act.Should().Throw<WebPushDecryptionException>().Which, keys);
    }

    [Theory]
    [InlineData(null, "dh=BAAA")]
    [InlineData("salt=AAAA", "dh=BAAA")]
    [InlineData("salt=AQIDBAUGBwgJCgsMDQ4PEA", null)]
    [InlineData("salt=AQIDBAUGBwgJCgsMDQ4PEA", "p256ecdsa=BAAA")]
    [InlineData("salt=AQIDBAUGBwgJCgsMDQ4PEA; rs=1", "dh=BAAA")]
    public void ADraftPush_WithoutItsHeaders_Fails(string? encryption, string? cryptoKey) {
        var act = () => WebPushDecryptor.Decrypt(RfcKeys, RfcBody, "aesgcm", encryption, cryptoKey);

        act.Should().Throw<WebPushDecryptionException>().WithMessage("*header*");
    }

    [Fact]
    public void AnUnknownEncoding_Fails() {
        var act = () => WebPushDecryptor.Decrypt(RfcKeys, RfcBody, "gzip", null, null);

        act.Should().Throw<WebPushDecryptionException>().WithMessage("*neither aes128gcm nor aesgcm*");
    }

    [Fact]
    public void AnEmptyBody_Fails() {
        var act = () => WebPushDecryptor.Decrypt(RfcKeys, [], "aes128gcm", null, null);

        act.Should().Throw<WebPushDecryptionException>();
    }

    [Fact]
    public void NoKeys_AreRefused() {
        var act = () => WebPushDecryptor.Decrypt(null!, RfcBody, "aes128gcm", null, null);

        act.Should().Throw<ArgumentNullException>().WithParameterName("keys");
    }

    [Fact]
    public void ThePushNotification_LeavesItsTokenOutOfToString() {
        var keys = WebPushKeys.Create();
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = WebPushTestEncryptor.EncryptStandard(keys, sender, Salt, Encoding.UTF8.GetBytes(NotificationJson));

        var text = WebPushDecryptor.Decrypt(keys, body, "aes128gcm", null, null).ToString();

        text.Should().Contain("4021").And.Contain("You were mentioned by Bob").And.NotContain(AccessToken);
    }

    private static void AssertNamesNoKey(Exception exception, WebPushKeys keys) {
        var text = exception.ToString();
        var exported = keys.Export().Split('.');

        text.Should().NotContain(keys.PublicKey).And.NotContain(keys.AuthSecret).And.NotContain(exported[1]);
    }
}
