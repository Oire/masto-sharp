using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// The live suite's server, read from the environment: <c>MASTOSHARP_LIVE_SERVER</c> (its address),
/// and either <c>MASTOSHARP_LIVE_TOKEN</c> or the accounts' e-mail and password
/// (<c>MASTOSHARP_LIVE_ALICE_EMAIL</c>, <c>…_PASSWORD</c>, and the same for <c>BOB</c>), or their
/// tokens (<c>MASTOSHARP_LIVE_ALICE_TOKEN</c>, <c>MASTOSHARP_LIVE_BOB_TOKEN</c>).
/// <c>MASTOSHARP_LIVE_CA</c> names a root certificate to trust for that server, and only that.
/// Tests that change anything also need <c>MASTOSHARP_LIVE_WRITE=1</c>, and admin tests
/// <c>MASTOSHARP_LIVE_ADMIN=1</c>; nobody sets either against a real account with followers.
/// </summary>
public static class LiveServer {
    /// <summary>The trait every live test carries, so <c>--filter Category=Live</c> picks them.</summary>
    public const string Category = "Live";

    private static readonly Lazy<X509Certificate2?> Root = new(LoadRoot);
    private static readonly Lazy<HttpClient> SharedHttpClient = new(() => new HttpClient(CreateHandler(cookies: false)));
    private static readonly SemaphoreSlim SignInLock = new(1, 1);
    private static readonly Dictionary<string, string> Tokens = new(StringComparer.Ordinal);

    /// <summary>Gets the server's address, or <see langword="null"/> where none is set.</summary>
    public static Uri? Address {
        get {
            var value = Environment.GetEnvironmentVariable("MASTOSHARP_LIVE_SERVER");

            return string.IsNullOrWhiteSpace(value) ? null : new Uri(value.Trim());
        }
    }

    /// <summary>Gets whether tests that post, follow or change anything may run.</summary>
    public static bool CanWrite => Environment.GetEnvironmentVariable("MASTOSHARP_LIVE_WRITE") == "1";

    /// <summary>Gets whether admin tests may run.</summary>
    public static bool CanAdmin => Environment.GetEnvironmentVariable("MASTOSHARP_LIVE_ADMIN") == "1";

    /// <summary>Gets the options every live client uses: an <see cref="HttpClient"/> that trusts the root.</summary>
    public static MastodonClientOptions ClientOptions => new() { HttpClient = SharedHttpClient.Value };

    /// <summary>Gets streaming options whose sockets trust the root too.</summary>
    public static StreamingOptions StreamingOptions => new() {
        ConfigureWebSocket = options => {
            if (Root.Value is not null) {
                options.RemoteCertificateValidationCallback = (_, certificate, chain, errors) =>
                    ValidateCertificate(certificate, chain, errors);
            }
        },
    };

    /// <summary>Skips the test where no live server is set.</summary>
    public static void RequireServer() =>
        Skip.If(Address is null, "MASTOSHARP_LIVE_SERVER is not set: the live suite skips.");

    /// <summary>Skips the test where no live server is set or writing is not allowed.</summary>
    public static void RequireWrite() {
        RequireServer();
        Skip.IfNot(CanWrite, "MASTOSHARP_LIVE_WRITE is not 1: the tests that change anything skip.");
    }

    /// <summary>Skips the test where no live server is set or admin tests are not allowed.</summary>
    public static void RequireAdmin() {
        RequireServer();
        Skip.IfNot(CanAdmin, "MASTOSHARP_LIVE_ADMIN is not 1: the admin tests skip.");
    }

    /// <summary>
    /// Gets a client for <c>alice</c>, the main account (an admin on the Docker servers), or for
    /// the account of <c>MASTOSHARP_LIVE_TOKEN</c>.
    /// </summary>
    public static async Task<MastodonClient> GetAliceAsync() {
        RequireServer();
        var token = Environment.GetEnvironmentVariable("MASTOSHARP_LIVE_TOKEN");

        if (string.IsNullOrWhiteSpace(token)) {
            token = await GetTokenAsync("ALICE");
        }

        return new MastodonClient(Address!, token, ClientOptions);
    }

    /// <summary>Gets a client for <c>bob</c>, the other party; skips where no <c>bob</c> is set.</summary>
    public static async Task<MastodonClient> GetBobAsync() {
        RequireServer();

        return new MastodonClient(Address!, await GetTokenAsync("BOB"), ClientOptions);
    }

    /// <summary>
    /// Skips the test where the client's server does not support <paramref name="feature"/>
    /// (<see cref="FeatureSupport.Unsupported"/>); an unknown answer runs it.
    /// </summary>
    public static async Task<ServerInfo> RequireFeatureAsync(MastodonClient client, ServerFeature feature) {
        var server = await client.GetServerAsync();
        Skip.If(
            ServerFeatures.Get(server, feature) == FeatureSupport.Unsupported,
            $"{server.SoftwareName} {server.RawVersion} does not support {feature}.");

        return server;
    }

    /// <summary>Gets whether the client's server supports <paramref name="feature"/> or may.</summary>
    public static async Task<bool> MaySupportAsync(MastodonClient client, ServerFeature feature) =>
        ServerFeatures.Get(await client.GetServerAsync(), feature) != FeatureSupport.Unsupported;

    /// <summary>
    /// Creates the handler of an <see cref="HttpClient"/> that trusts the root of
    /// <c>MASTOSHARP_LIVE_CA</c> (and every certificate the system trusts), with a cookie
    /// container for <see cref="LiveSignIn"/>'s browser and no automatic redirects there.
    /// </summary>
    public static HttpClientHandler CreateHandler(bool cookies) {
        var handler = new HttpClientHandler();

        if (cookies) {
            handler.UseCookies = true;
            handler.CookieContainer = new System.Net.CookieContainer();
            handler.AllowAutoRedirect = false;
        }

        if (Root.Value is not null) {
            handler.ServerCertificateCustomValidationCallback = (_, certificate, chain, errors) =>
                ValidateCertificate(certificate, chain, errors);
        }

        return handler;
    }

    private static async Task<string> GetTokenAsync(string account) {
        var token = Environment.GetEnvironmentVariable($"MASTOSHARP_LIVE_{account}_TOKEN");

        if (!string.IsNullOrWhiteSpace(token)) {
            return token;
        }

        var email = Environment.GetEnvironmentVariable($"MASTOSHARP_LIVE_{account}_EMAIL");
        var password = Environment.GetEnvironmentVariable($"MASTOSHARP_LIVE_{account}_PASSWORD");
        Skip.If(
            string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password),
            $"Neither MASTOSHARP_LIVE_{account}_TOKEN nor MASTOSHARP_LIVE_{account}_EMAIL and _PASSWORD is set.");

        await SignInLock.WaitAsync();

        try {
            var key = $"{Address}|{account}";

            if (Tokens.TryGetValue(key, out var cached)) {
                return cached;
            }

            // read write follow push, and the admin scopes for alice where admin tests may run.
            List<string> scopes = [OAuthScopes.Read, OAuthScopes.Write, OAuthScopes.Follow, OAuthScopes.Push];

            if (account == "ALICE" && CanAdmin) {
                scopes.AddRange([OAuthScopes.AdminRead, OAuthScopes.AdminWrite]);
            }

            token = await LiveSignIn.GetTokenAsync(Address!, email!, password!, new OAuthScopes(scopes));
            Tokens[key] = token;

            return token;
        } finally {
            SignInLock.Release();
        }
    }

    private static bool ValidateCertificate(X509Certificate? certificate, X509Chain? presented, SslPolicyErrors errors) {
        if (errors == SslPolicyErrors.None) {
            return true;
        }

        // Only a chain that ends at the one root given is trusted, and only when the name matched.
        if (certificate is null || Root.Value is null || errors != SslPolicyErrors.RemoteCertificateChainErrors) {
            return false;
        }

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(Root.Value);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

        // The intermediate the server sent with its certificate.
        if (presented is not null) {
            foreach (var element in presented.ChainElements) {
                chain.ChainPolicy.ExtraStore.Add(element.Certificate);
            }
        }

        using var leaf = new X509Certificate2(certificate);

        return chain.Build(leaf);
    }

    private static X509Certificate2? LoadRoot() {
        var path = Environment.GetEnvironmentVariable("MASTOSHARP_LIVE_CA");

        return string.IsNullOrWhiteSpace(path) ? null : X509CertificateLoader.LoadCertificateFromFile(path);
    }
}
