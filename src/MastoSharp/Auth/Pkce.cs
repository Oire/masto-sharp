using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// PKCE (RFC 7636) and the <c>state</c> parameter: random values from
/// <see cref="RandomNumberGenerator"/>, written in base64url.
/// </summary>
internal static class Pkce {
    /// <summary>The challenge method the library sends, the only one Mastodon takes.</summary>
    public const string ChallengeMethod = "S256";

    /// <summary>Creates a verifier: 48 random bytes, which base64url writes as 64 characters.</summary>
    public static string CreateVerifier() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(48));

    /// <summary>Creates the S256 challenge of a verifier: the base64url of its SHA-256.</summary>
    public static string CreateChallenge(string verifier) =>
        Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    /// <summary>Creates a <c>state</c>: 32 random bytes in base64url.</summary>
    public static string CreateState() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
}
