namespace Oire.MastoSharp.Models;

/// <summary>
/// A server's description, its limits and its rules: the instance document (<c>GET /api/v2/instance</c>). On a server
/// that has only the older document (<c>GET /api/v1/instance</c>, before Mastodon 4.0, and some other servers), the
/// fields that exist there are mapped into this type, and the others keep their defaults.
/// </summary>
public sealed record Instance {
    /// <summary>
    /// Gets the server's domain. On Mastodon it is the domain in the server's handles (its WebFinger domain), which can
    /// differ from the host that serves the API; GoToSocial gives its host here and the handles' domain in
    /// <see cref="AccountDomain"/>. <see cref="Servers.ServerInfo.AccountDomain"/> reads the right one.
    /// </summary>
    public string Domain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the domain in the server's handles where the server sends it apart from <see cref="Domain"/>
    /// (GoToSocial's <c>account_domain</c>, which differs from its host on a split-domain server), or
    /// <see langword="null"/> when the server sends none (Mastodon, whose <see cref="Domain"/> is that domain).
    /// </summary>
    public string? AccountDomain { get; init; }

    /// <summary>Gets the server's name.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the version the server reports, as it reports it. <see cref="Servers.ServerInfo"/> holds it parsed.
    /// </summary>
    public string Version { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the software's source code, or an empty string when the server sent none.</summary>
    public string SourceUrl { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets a short plain-text description of the server.</summary>
    public string Description { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the year of the current Wrapstodon (annual report) campaign, or <see langword="null"/> when there is none.
    /// Mastodon 4.6.
    /// </summary>
    public int? Wrapstodon { get; init; }

    /// <summary>Gets the server's usage figures.</summary>
    public InstanceUsage Usage { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the image that represents the server.</summary>
    public InstanceThumbnail Thumbnail { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the sizes of the server's icon. Mastodon 4.3; empty when the server sent none.</summary>
    public IReadOnlyList<InstanceIcon> Icon { get; init => field = value ?? []; } = [];

    /// <summary>Gets the main languages of the server and its staff, as ISO 639 codes.</summary>
    public IReadOnlyList<string> Languages { get; init => field = value ?? []; } = [];

    /// <summary>Gets the server's limits and the addresses a client needs.</summary>
    public InstanceConfiguration Configuration { get; init => field = value ?? new(); } = new();

    /// <summary>Gets how new users sign up.</summary>
    public InstanceRegistrations Registrations { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the API versions the server reports. Mastodon 4.3.</summary>
    public InstanceApiVersions ApiVersions { get; init => field = value ?? new(); } = new();

    /// <summary>Gets who to contact about the server.</summary>
    public InstanceContact Contact { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the server's rules.</summary>
    public IReadOnlyList<InstanceRule> Rules { get; init => field = value ?? []; } = [];

    /// <summary>Gets Akkoma's and Pleroma's extension, or <see langword="null"/> on other servers.</summary>
    public InstancePleroma? Pleroma { get; init; }
}
