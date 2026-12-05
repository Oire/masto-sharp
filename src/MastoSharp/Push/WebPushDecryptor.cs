using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Push;

/// <summary>
/// Decrypts the Web Pushes a server sends to a subscription's endpoint, in either encoding Mastodon
/// uses: RFC 8291's <c>aes128gcm</c> (a subscription made with
/// <see cref="PushSubscriptionParameters.Standard"/>, Mastodon 4.4) and the older draft's
/// <c>aesgcm</c> (every other subscription).
/// </summary>
/// <remarks>
/// Give it the push's body and three of its HTTP headers as the endpoint received them:
/// <c>Content-Encoding</c>, and for <c>aesgcm</c> <c>Encryption</c> and <c>Crypto-Key</c>, which
/// <c>aes128gcm</c> does without (its body carries what they hold). It logs nothing. A relay that
/// forwards pushes to an application forwards those headers with the body.
/// </remarks>
public static class WebPushDecryptor {
    private const int SaltLength = 16;
    private const int PublicKeyLength = 65;
    private const int TagLength = 16;
    private const int KeyLength = 16;
    private const int NonceLength = 12;
    private const int SecretLength = 32;
    private const int DefaultDraftRecordSize = 4096;

    /// <summary>
    /// Decrypts a push and reads the notification it holds.
    /// </summary>
    /// <param name="keys">The keys the subscription was made with.</param>
    /// <param name="body">The push's body, as received.</param>
    /// <param name="contentEncoding">
    /// The push's <c>Content-Encoding</c> header, <c>aes128gcm</c> or <c>aesgcm</c>; when it is
    /// <see langword="null"/> or empty, <c>aesgcm</c> if <paramref name="encryptionHeader"/> is
    /// given, else <c>aes128gcm</c>.
    /// </param>
    /// <param name="encryptionHeader">
    /// The push's <c>Encryption</c> header (<c>salt=…</c>), which <c>aesgcm</c> needs; ignored for
    /// <c>aes128gcm</c>.
    /// </param>
    /// <param name="cryptoKeyHeader">
    /// The push's <c>Crypto-Key</c> header (<c>dh=…</c>, often with <c>p256ecdsa=…</c>), which
    /// <c>aesgcm</c> needs; ignored for <c>aes128gcm</c>.
    /// </param>
    /// <returns>The notification the push holds.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keys"/> is <see langword="null"/>.</exception>
    /// <exception cref="WebPushDecryptionException">
    /// The encoding is not one of the two, a header or the body is malformed or cut short, the push
    /// was encrypted for other keys, or what it holds is not a notification. The message names no
    /// key and shows nothing from the push.
    /// </exception>
    public static PushNotification Decrypt(WebPushKeys keys, ReadOnlySpan<byte> body, string? contentEncoding,
        string? encryptionHeader, string? cryptoKeyHeader) {
        var payload = DecryptPayload(keys, body, contentEncoding, encryptionHeader, cryptoKeyHeader);

        try {
            return JsonSerializer.Deserialize(payload, MastodonJsonContext.Default.PushNotification)
                ?? throw new WebPushDecryptionException("The decrypted push is null, not a notification.");
        } catch (JsonException exception) {
            throw new WebPushDecryptionException("The decrypted push is not a notification.", exception);
        }
    }

    /// <summary>Decrypts a push and returns what it holds, unread.</summary>
    internal static byte[] DecryptPayload(WebPushKeys keys, ReadOnlySpan<byte> body, string? contentEncoding,
        string? encryptionHeader, string? cryptoKeyHeader) {
        ArgumentNullException.ThrowIfNull(keys);

        var encoding = contentEncoding?.Trim();

        if (string.IsNullOrEmpty(encoding)) {
            encoding = encryptionHeader is null ? "aes128gcm" : "aesgcm";
        }

        try {
            return encoding.ToUpperInvariant() switch {
                "AES128GCM" => DecryptStandard(keys, body),
                "AESGCM" => DecryptDraft(keys, body, encryptionHeader, cryptoKeyHeader),
                _ => throw new WebPushDecryptionException(
                    $"The push's content encoding \"{encoding}\" is neither aes128gcm nor aesgcm."),
            };
        } catch (CryptographicException exception) {
            throw new WebPushDecryptionException(
                "The push could not be decrypted: it was encrypted for other keys, or it was changed or cut short.",
                exception);
        }
    }

    /// <summary>RFC 8291 and RFC 8188: the salt, the record size and the sender's key head the body.</summary>
    private static byte[] DecryptStandard(WebPushKeys keys, ReadOnlySpan<byte> body) {
        const int HeaderLength = SaltLength + 4 + 1;

        if (body.Length < HeaderLength) {
            throw new WebPushDecryptionException("The push is too short for an aes128gcm header.");
        }

        var salt = body[..SaltLength];
        var recordSize = BinaryPrimitives.ReadUInt32BigEndian(body[SaltLength..(SaltLength + 4)]);
        int keyIdLength = body[SaltLength + 4];

        if (recordSize <= TagLength + 1) {
            throw new WebPushDecryptionException("The push's aes128gcm record size is too small.");
        }

        if (keyIdLength != PublicKeyLength) {
            throw new WebPushDecryptionException("The push's aes128gcm header does not hold the sender's P-256 key.");
        }

        if (body.Length <= HeaderLength + keyIdLength) {
            throw new WebPushDecryptionException("The push is cut short: it has no content after its aes128gcm header.");
        }

        var senderKey = body.Slice(HeaderLength, keyIdLength);
        var secret = Agree(keys, senderKey);

        Span<byte> keyInfo = stackalloc byte[14 + PublicKeyLength * 2];
        "WebPush: info\0"u8.CopyTo(keyInfo);
        keys.PublicKeyBytes.CopyTo(keyInfo[14..]);
        senderKey.CopyTo(keyInfo[(14 + PublicKeyLength)..]);

        Span<byte> ikm = stackalloc byte[SecretLength];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, ikm, keys.AuthSecretBytes, keyInfo);

        Span<byte> key = stackalloc byte[KeyLength];
        Span<byte> nonce = stackalloc byte[NonceLength];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, key, salt, "Content-Encoding: aes128gcm\0"u8);
        HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, nonce, salt, "Content-Encoding: nonce\0"u8);

        var records = body[(HeaderLength + keyIdLength)..];
        var size = (int)Math.Min(recordSize, int.MaxValue);
        var output = new ArrayBufferWriter<byte>(records.Length);
        using var aes = new AesGcm(key, TagLength);

        var sequence = 0UL;

        for (var offset = 0; offset < records.Length; offset += size, sequence++) {
            var record = records.Slice(offset, Math.Min(size, records.Length - offset));
            var isLast = offset + record.Length >= records.Length;
            var plaintext = DecryptRecord(aes, nonce, sequence, record);

            var end = plaintext.AsSpan().LastIndexOfAnyExcept((byte)0);
            var delimiter = end < 0 ? 0 : plaintext[end];

            if (delimiter != (isLast ? 2 : 1)) {
                throw new WebPushDecryptionException(isLast && delimiter == 1
                    ? "The push is cut short: its last record is not marked as the last."
                    : "The push's aes128gcm padding is malformed.");
            }

            output.Write(plaintext.AsSpan(0, end));
        }

        return output.WrittenSpan.ToArray();
    }

    /// <summary>
    /// The draft (<c>aesgcm</c>): the salt is in the <c>Encryption</c> header, the sender's key in
    /// <c>Crypto-Key</c>, and each record starts with its padding's length.
    /// </summary>
    private static byte[] DecryptDraft(WebPushKeys keys, ReadOnlySpan<byte> body, string? encryptionHeader,
        string? cryptoKeyHeader) {
        var salt = HeaderParameter(encryptionHeader, "salt") is { } saltText ? WebPushKeys.Decode(saltText) : null;

        if (salt is not { Length: SaltLength }) {
            throw new WebPushDecryptionException("The push's Encryption header has no 16-byte salt, which aesgcm needs.");
        }

        var recordSize = DefaultDraftRecordSize;

        if (HeaderParameter(encryptionHeader, "rs") is { } recordSizeText
            && (!int.TryParse(recordSizeText, out recordSize) || recordSize < 3)) {
            throw new WebPushDecryptionException("The push's Encryption header has a malformed record size.");
        }

        var senderKey = HeaderParameter(cryptoKeyHeader, "dh") is { } keyText ? WebPushKeys.Decode(keyText) : null;

        if (senderKey is not { Length: PublicKeyLength }) {
            throw new WebPushDecryptionException("The push's Crypto-Key header has no P-256 dh key, which aesgcm needs.");
        }

        if (body.IsEmpty) {
            throw new WebPushDecryptionException("The push has no content.");
        }

        var secret = Agree(keys, senderKey);

        Span<byte> ikm = stackalloc byte[SecretLength];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, ikm, keys.AuthSecretBytes, "Content-Encoding: auth\0"u8);

        // The context: "P-256", a zero, then each key's length (two bytes) and the key, the receiver's first.
        Span<byte> context = stackalloc byte[6 + (2 + PublicKeyLength) * 2];
        "P-256\0"u8.CopyTo(context);
        BinaryPrimitives.WriteUInt16BigEndian(context[6..], PublicKeyLength);
        keys.PublicKeyBytes.CopyTo(context[8..]);
        BinaryPrimitives.WriteUInt16BigEndian(context[(8 + PublicKeyLength)..], PublicKeyLength);
        senderKey.CopyTo(context[(10 + PublicKeyLength)..]);

        Span<byte> key = stackalloc byte[KeyLength];
        Span<byte> nonce = stackalloc byte[NonceLength];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, key, salt, [.. "Content-Encoding: aesgcm\0"u8, .. context]);
        HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, nonce, salt, [.. "Content-Encoding: nonce\0"u8, .. context]);

        var size = (int)Math.Min((long)recordSize + TagLength, int.MaxValue);
        var output = new ArrayBufferWriter<byte>(body.Length);
        using var aes = new AesGcm(key, TagLength);

        var sequence = 0UL;

        for (var offset = 0; offset < body.Length; offset += size, sequence++) {
            var record = body.Slice(offset, Math.Min(size, body.Length - offset));
            var plaintext = DecryptRecord(aes, nonce, sequence, record);

            var padding = plaintext.Length < 2 ? int.MaxValue : BinaryPrimitives.ReadUInt16BigEndian(plaintext);

            if (padding > plaintext.Length - 2) {
                throw new WebPushDecryptionException("The push's aesgcm padding is malformed.");
            }

            output.Write(plaintext.AsSpan(2 + padding));
        }

        return output.WrittenSpan.ToArray();
    }

    private static byte[] DecryptRecord(AesGcm aes, ReadOnlySpan<byte> baseNonce, ulong sequence,
        ReadOnlySpan<byte> record) {
        if (record.Length <= TagLength) {
            throw new WebPushDecryptionException("The push is cut short: a record is shorter than its tag.");
        }

        // Each record's nonce is the base nonce with the record's number XORed into its last bytes.
        Span<byte> nonce = stackalloc byte[NonceLength];
        baseNonce.CopyTo(nonce);
        BinaryPrimitives.WriteUInt64BigEndian(nonce[4..], BinaryPrimitives.ReadUInt64BigEndian(nonce[4..]) ^ sequence);

        var plaintext = new byte[record.Length - TagLength];
        aes.Decrypt(nonce, record[..^TagLength], record[^TagLength..], plaintext);

        return plaintext;
    }

    private static byte[] Agree(WebPushKeys keys, ReadOnlySpan<byte> senderKey) {
        if (senderKey[0] != 0x04) {
            throw new WebPushDecryptionException("The push's sender key is not an uncompressed P-256 point.");
        }

        using var receiver = keys.CreateKeyPair();
        using var sender = ECDiffieHellman.Create(new ECParameters {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = WebPushKeys.ToPoint(senderKey),
        });

        return receiver.DeriveRawSecretAgreement(sender.PublicKey);
    }

    /// <summary>
    /// Reads a parameter from an <c>Encryption</c> or <c>Crypto-Key</c> header, whose parameters
    /// are separated by semicolons, and its entries by commas; the first one named wins.
    /// </summary>
    private static string? HeaderParameter(string? header, string name) {
        if (header is null) {
            return null;
        }

        foreach (var part in header.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
            var equals = part.IndexOf('=');

            if (equals > 0 && part[..equals].Trim().Equals(name, StringComparison.OrdinalIgnoreCase)) {
                return part[(equals + 1)..].Trim().Trim('"');
            }
        }

        return null;
    }
}
