using System.Buffers.Text;
using System.Security.Cryptography;

namespace Oire.MastoSharp.Push;

/// <summary>
/// The receiver's keys for Web Push: a P-256 key pair and a 16-byte auth secret. The server
/// encrypts each push for them, and <see cref="WebPushDecryptor"/> decrypts it with them.
/// <see cref="ToString"/> shows neither the private key nor the auth secret.
/// </summary>
/// <remarks>
/// <para>
/// Make the keys once with <see cref="Create"/>, send <see cref="PublicKey"/> and
/// <see cref="AuthSecret"/> with the subscription
/// (<see cref="PushSubscriptionParameters.P256dh"/> and <see cref="PushSubscriptionParameters.Auth"/>),
/// and keep them with <see cref="Export"/> and <see cref="Import"/> for as long as the
/// subscription lasts: pushes made for one set of keys cannot be read with another.
/// </para>
/// <para>
/// Who needs this: an application with an endpoint that receives pushes, such as a mobile app, or
/// a relay that a desktop application polls. A desktop application that stays connected streams
/// instead (<see cref="MastodonClient.Streaming"/>).
/// </para>
/// </remarks>
public sealed class WebPushKeys {
    private const int PublicKeyLength = 65;
    private const int PrivateKeyLength = 32;
    private const int AuthSecretLength = 16;

    private readonly byte[] publicKey;
    private readonly byte[] privateKey;
    private readonly byte[] authSecret;

    private WebPushKeys(byte[] publicKey, byte[] privateKey, byte[] authSecret) {
        this.publicKey = publicKey;
        this.privateKey = privateKey;
        this.authSecret = authSecret;
        PublicKey = Base64Url.EncodeToString(publicKey);
        AuthSecret = Base64Url.EncodeToString(authSecret);
    }

    /// <summary>
    /// Gets the public key, an uncompressed P-256 point in base64url, for
    /// <see cref="PushSubscriptionParameters.P256dh"/>.
    /// </summary>
    public string PublicKey { get; }

    /// <summary>
    /// Gets the auth secret, 16 random bytes in base64url, for
    /// <see cref="PushSubscriptionParameters.Auth"/>. Treat it as a password.
    /// </summary>
    public string AuthSecret { get; }

    internal ReadOnlySpan<byte> PublicKeyBytes => publicKey;

    internal ReadOnlySpan<byte> AuthSecretBytes => authSecret;

    /// <summary>Makes a new P-256 key pair and a new random auth secret.</summary>
    /// <returns>The new keys.</returns>
    public static WebPushKeys Create() {
        using var keyPair = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var parameters = keyPair.ExportParameters(includePrivateParameters: true);

        return new(ToPublicKey(parameters.Q), parameters.D!, RandomNumberGenerator.GetBytes(AuthSecretLength));
    }

    /// <summary>
    /// Reads keys that <see cref="Export"/> wrote.
    /// </summary>
    /// <param name="exported">The text <see cref="Export"/> returned.</param>
    /// <returns>The keys.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exported"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">
    /// <paramref name="exported"/> is not what <see cref="Export"/> writes, or its keys do not make a
    /// valid P-256 key pair. The message shows no part of it.
    /// </exception>
    public static WebPushKeys Import(string exported) {
        ArgumentNullException.ThrowIfNull(exported);

        var parts = exported.Trim().Split('.');

        if (parts.Length != 3
            || Decode(parts[0]) is not { Length: PublicKeyLength } publicKey
            || publicKey[0] != 0x04
            || Decode(parts[1]) is not { Length: PrivateKeyLength } privateKey
            || Decode(parts[2]) is not { Length: AuthSecretLength } authSecret) {
            throw new FormatException("The text is not Web Push keys as WebPushKeys.Export writes them.");
        }

        var keys = new WebPushKeys(publicKey, privateKey, authSecret);

        try {
            using var keyPair = keys.CreateKeyPair();
        } catch (CryptographicException exception) {
            throw new FormatException("The Web Push keys are not a valid P-256 key pair.", exception);
        }

        return keys;
    }

    /// <summary>
    /// Writes the keys as text, for <see cref="Import"/> to read back: the public key, the private
    /// key and the auth secret, each base64url, joined by dots. The text holds the private key and
    /// the auth secret: keep it where the application keeps its passwords.
    /// </summary>
    /// <returns>The keys as text.</returns>
    public string Export() =>
        $"{PublicKey}.{Base64Url.EncodeToString(privateKey)}.{AuthSecret}";

    /// <summary>Returns the type's name and the public key; never the private key or the auth secret.</summary>
    /// <returns>A description of the keys.</returns>
    public override string ToString() => $"{nameof(WebPushKeys)} {{ {nameof(PublicKey)} = {PublicKey} }}";

    /// <summary>Makes the key pair the keys hold, for one key agreement; the caller disposes of it.</summary>
    internal ECDiffieHellman CreateKeyPair() =>
        ECDiffieHellman.Create(new ECParameters {
            Curve = ECCurve.NamedCurves.nistP256,
            D = (byte[])privateKey.Clone(),
            Q = ToPoint(publicKey),
        });

    /// <summary>
    /// Reads base64url, with or without padding, and standard base64 too, as some servers send it;
    /// <see langword="null"/> when the text is neither.
    /// </summary>
    internal static byte[]? Decode(string text) {
        var normalized = text.Trim().TrimEnd('=').Replace('+', '-').Replace('/', '_');

        try {
            return Base64Url.DecodeFromChars(normalized);
        } catch (FormatException) {
            return null;
        }
    }

    /// <summary>Gives a point on P-256 as the uncompressed 65 bytes the wire uses.</summary>
    internal static byte[] ToPublicKey(ECPoint point) => [0x04, .. point.X!, .. point.Y!];

    /// <summary>Reads an uncompressed P-256 point the wire gives as 65 bytes.</summary>
    internal static ECPoint ToPoint(ReadOnlySpan<byte> publicKey) =>
        new() { X = publicKey[1..33].ToArray(), Y = publicKey[33..65].ToArray() };
}
