using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Servers;

/// <summary>
/// The software a server runs, as its NodeInfo document's <c>software.name</c> gives it. An open
/// set: a name the library does not know is kept as the server reported it, so a server the
/// library does not know yet still has a name, and it round-trips. Names compare as the server
/// reported them, except that a known name in other letter case reads as the known value.
/// </summary>
/// <remarks>
/// <see cref="Unidentified"/> (an empty name) is a server that answered Mastodon's API without
/// saying what it runs. The type reads a null name as empty, so <c>default(ServerSoftware)</c> is
/// the same value.
/// </remarks>
[JsonConverter(typeof(OpenEnumConverter<ServerSoftware>))]
public readonly record struct ServerSoftware: IOpenEnum<ServerSoftware> {
    private static readonly Dictionary<string, ServerSoftware> KnownNames = new(StringComparer.OrdinalIgnoreCase);

    // Null for an empty name, so that default(ServerSoftware) equals Unidentified.
    private readonly string? name;

    /// <summary>Initializes the value for a name as a server reports it.</summary>
    /// <param name="value">The name, such as <c>mastodon</c>; <see langword="null"/> reads as empty.</param>
    public ServerSoftware(string? value) => name = string.IsNullOrEmpty(value) ? null : value;

    /// <summary>Gets a server that answered Mastodon's API without saying what it runs (an empty name).</summary>
    public static ServerSoftware Unidentified { get; }

    /// <summary>Mastodon (<c>mastodon</c>), glitch-soc and Hometown included.</summary>
    public static ServerSoftware Mastodon { get; } = Known("mastodon");

    /// <summary>Fedibird (<c>fedibird</c>), a Mastodon fork.</summary>
    public static ServerSoftware Fedibird { get; } = Known("fedibird");

    /// <summary>GoToSocial (<c>gotosocial</c>).</summary>
    public static ServerSoftware GoToSocial { get; } = Known("gotosocial");

    /// <summary>Akkoma (<c>akkoma</c>), a Pleroma fork.</summary>
    public static ServerSoftware Akkoma { get; } = Known("akkoma");

    /// <summary>Pleroma (<c>pleroma</c>).</summary>
    public static ServerSoftware Pleroma { get; } = Known("pleroma");

    /// <summary>Friendica (<c>friendica</c>).</summary>
    public static ServerSoftware Friendica { get; } = Known("friendica");

    /// <summary>Mitra (<c>mitra</c>).</summary>
    public static ServerSoftware Mitra { get; } = Known("mitra");

    /// <summary>Iceshrimp.NET (<c>Iceshrimp.NET</c>).</summary>
    public static ServerSoftware IceshrimpNet { get; } = Known("Iceshrimp.NET");

    /// <summary>Sharkey (<c>sharkey</c>), a Misskey fork with a Mastodon-compatible API.</summary>
    public static ServerSoftware Sharkey { get; } = Known("sharkey");

    /// <summary>Firefish (<c>firefish</c>), archived in 2024; treated like Sharkey.</summary>
    public static ServerSoftware Firefish { get; } = Known("firefish");

    /// <summary>Pixelfed (<c>pixelfed</c>).</summary>
    public static ServerSoftware Pixelfed { get; } = Known("pixelfed");

    /// <summary>Hollo (<c>hollo</c>).</summary>
    public static ServerSoftware Hollo { get; } = Known("hollo");

    /// <summary>snac (<c>snac</c>).</summary>
    public static ServerSoftware Snac { get; } = Known("snac");

    /// <summary>Takahē (<c>takahe</c>).</summary>
    public static ServerSoftware Takahe { get; } = Known("takahe");

    /// <summary>
    /// Misskey (<c>misskey</c>), which has no Mastodon API: detection reports it in a
    /// <see cref="MastodonApiNotSupportedException"/>.
    /// </summary>
    public static ServerSoftware Misskey { get; } = Known("misskey");

    /// <summary>
    /// Gets the name, as the server reported it (or as the library knows it); empty when there is none.
    /// </summary>
    public string Value => name ?? string.Empty;

    // Sharkey's Mastodon layer came from Firefish's, so Firefish gets Sharkey's requests wherever
    // they differ from Mastodon's: the quote field, the reaction paths and the single
    // notification's path.
    internal bool IsSharkeyLike => this == Sharkey || this == Firefish;

    /// <summary>
    /// Gets the value for a name a server reports: the known value when the name is one the library
    /// knows, in any letter case, otherwise the name as reported.
    /// </summary>
    /// <param name="name">The name, such as NodeInfo's <c>software.name</c>.</param>
    /// <returns>The value.</returns>
    public static ServerSoftware FromName(string? name) =>
        string.IsNullOrEmpty(name) ? Unidentified
        : KnownNames.TryGetValue(name, out var known) ? known
        : new ServerSoftware(name);

    /// <summary>Returns the name, or an empty string when there is none.</summary>
    /// <returns>The name.</returns>
    public override string ToString() => Value;

    static ServerSoftware IOpenEnum<ServerSoftware>.FromValue(string value) => FromName(value);

    private static ServerSoftware Known(string name) {
        var software = new ServerSoftware(name);
        KnownNames.Add(name, software);

        return software;
    }
}
