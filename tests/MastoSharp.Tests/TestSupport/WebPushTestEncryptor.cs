using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using Oire.MastoSharp.Push;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Encrypts a push as a server would, for the decryptor's tests: RFC 8291's <c>aes128gcm</c> and
/// the older draft's <c>aesgcm</c>, written from the specifications apart from the library's code.
/// </summary>
public static class WebPushTestEncryptor {
    private const int TagLength = 16;

    /// <summary>Encrypts as <c>aes128gcm</c>: the whole body, its header included.</summary>
    public static byte[] EncryptStandard(WebPushKeys receiver, ECDiffieHellman sender, byte[] salt, byte[] plaintext,
        int recordSize = 4096) {
        var receiverKey = Base64Url.DecodeFromChars(receiver.PublicKey);
        var senderKey = PublicKeyOf(sender);
        var secret = Agree(sender, receiverKey);
        var keyInfo = Concat("WebPush: info\0"u8.ToArray(), receiverKey, senderKey);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, 32, Base64Url.DecodeFromChars(receiver.AuthSecret), keyInfo);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        var header = new byte[16 + 4 + 1];
        salt.CopyTo(header, 0);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(16), (uint)recordSize);
        header[20] = (byte)senderKey.Length;

        var chunkLength = recordSize - TagLength - 1;
        var records = new List<byte[]> { header, senderKey };

        for (var (offset, sequence) = (0, 0UL); offset < plaintext.Length; offset += chunkLength, sequence++) {
            var length = Math.Min(chunkLength, plaintext.Length - offset);
            var isLast = offset + length >= plaintext.Length;
            var record = Concat(plaintext.AsSpan(offset, length).ToArray(), [isLast ? (byte)2 : (byte)1]);
            records.Add(Seal(key, nonce, sequence, record));
        }

        return Concat([.. records]);
    }

    /// <summary>
    /// Encrypts as <c>aesgcm</c>: the body alone, whose salt and sender's key go in the
    /// <c>Encryption</c> and <c>Crypto-Key</c> headers. The first record carries the padding.
    /// </summary>
    public static byte[] EncryptDraft(WebPushKeys receiver, ECDiffieHellman sender, byte[] salt, byte[] plaintext,
        int recordSize = 4096, int padding = 0) {
        var receiverKey = Base64Url.DecodeFromChars(receiver.PublicKey);
        var senderKey = PublicKeyOf(sender);
        var secret = Agree(sender, receiverKey);
        var ikm = HKDF.DeriveKey(
            HashAlgorithmName.SHA256, secret, 32, Base64Url.DecodeFromChars(receiver.AuthSecret),
            "Content-Encoding: auth\0"u8.ToArray());
        var context = Concat("P-256\0"u8.ToArray(), [0, 65], receiverKey, [0, 65], senderKey);
        var key = HKDF.DeriveKey(
            HashAlgorithmName.SHA256, ikm, 16, salt, Concat("Content-Encoding: aesgcm\0"u8.ToArray(), context));
        var nonce = HKDF.DeriveKey(
            HashAlgorithmName.SHA256, ikm, 12, salt, Concat("Content-Encoding: nonce\0"u8.ToArray(), context));

        var records = new List<byte[]>();
        var offset = 0;
        var sequence = 0UL;

        do {
            var pad = sequence == 0 ? padding : 0;
            var length = Math.Min(recordSize - 2 - pad, plaintext.Length - offset);
            var prefix = new byte[2 + pad];
            BinaryPrimitives.WriteUInt16BigEndian(prefix, (ushort)pad);
            records.Add(Seal(key, nonce, sequence, Concat(prefix, plaintext.AsSpan(offset, length).ToArray())));
            offset += length;
            sequence++;
        } while (offset < plaintext.Length);

        return Concat([.. records]);
    }

    /// <summary>Gives a key pair's public key as the uncompressed 65 bytes the wire uses.</summary>
    public static byte[] PublicKeyOf(ECDiffieHellman keyPair) {
        var point = keyPair.ExportParameters(includePrivateParameters: false).Q;

        return Concat([0x04], point.X!, point.Y!);
    }

    private static byte[] Agree(ECDiffieHellman sender, byte[] receiverKey) {
        using var receiver = ECDiffieHellman.Create(new ECParameters {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new() { X = receiverKey[1..33], Y = receiverKey[33..] },
        });

        return sender.DeriveRawSecretAgreement(receiver.PublicKey);
    }

    private static byte[] Seal(byte[] key, byte[] baseNonce, ulong sequence, byte[] record) {
        var nonce = (byte[])baseNonce.Clone();
        BinaryPrimitives.WriteUInt64BigEndian(nonce.AsSpan(4), BinaryPrimitives.ReadUInt64BigEndian(nonce.AsSpan(4)) ^ sequence);

        var ciphertext = new byte[record.Length];
        var tag = new byte[TagLength];
        using var aes = new AesGcm(key, TagLength);
        aes.Encrypt(nonce, record, ciphertext, tag);

        return Concat(ciphertext, tag);
    }

    private static byte[] Concat(params byte[][] parts) => [.. parts.SelectMany(part => part)];
}
