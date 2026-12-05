namespace Oire.MastoSharp.Models;

/// <summary>
/// The older instance document (<c>GET /api/v1/instance</c>), deprecated since Mastodon 4.0, which servers before it
/// and some other servers serve alone. <see cref="Api.InstanceApi.GetAsync"/> maps it into an <see cref="Instance"/>.
/// </summary>
public sealed record LegacyInstance {
    /// <summary>
    /// Gets the domain in the server's handles. Mastodon sends a domain; Pleroma and Akkoma send an address.
    /// </summary>
    public string Uri { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the domain in the server's handles where the server sends it apart from <see cref="Uri"/>
    /// (GoToSocial's <c>account_domain</c>; GoToSocial gives its host in <see cref="Uri"/>), or
    /// <see langword="null"/> when the server sends none.
    /// </summary>
    public string? AccountDomain { get; init; }

    /// <summary>Gets the server's name.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets a short plain-text description of the server.</summary>
    public string ShortDescription { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the server's description (HTML, untrusted).</summary>
    public string Description { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the e-mail address to write to about the server.</summary>
    public string Email { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the version the server reports. Akkoma and Pleroma report <c>2.7.2 (compatible; Akkoma 3.15.2)</c>.
    /// </summary>
    public string Version { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the addresses a client needs.</summary>
    public LegacyInstanceUrls Urls { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the server's figures.</summary>
    public LegacyInstanceStats Stats { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the address of the server's image, or <see langword="null"/>.</summary>
    public string? Thumbnail { get; init; }

    /// <summary>Gets the main languages of the server and its staff.</summary>
    public IReadOnlyList<string> Languages { get; init => field = value ?? []; } = [];

    /// <summary>Gets whether the server takes new users.</summary>
    public bool Registrations { get; init; }

    /// <summary>Gets whether a moderator must approve each new user.</summary>
    public bool ApprovalRequired { get; init; }

    /// <summary>Gets whether users may invite others.</summary>
    public bool InvitesEnabled { get; init; }

    /// <summary>Gets the server's limits; only the ones this document has are set.</summary>
    public InstanceConfiguration Configuration { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the account to write to, or <see langword="null"/>.</summary>
    public Account? ContactAccount { get; init; }

    /// <summary>Gets the server's rules.</summary>
    public IReadOnlyList<InstanceRule> Rules { get; init => field = value ?? []; } = [];

    /// <summary>Gets Akkoma's and Pleroma's extension, or <see langword="null"/> on other servers.</summary>
    public InstancePleroma? Pleroma { get; init; }

    /// <summary>Maps the document into an <see cref="Instance"/>, where the fields exist.</summary>
    internal Instance ToInstance() =>
        new() {
            // Pleroma and Akkoma send an address here; Mastodon sends the domain.
            Domain = System.Uri.TryCreate(Uri, UriKind.Absolute, out var address) ? address.Authority : Uri,
            AccountDomain = AccountDomain,
            Title = Title,
            Version = Version,
            Description = ShortDescription.Length > 0 ? ShortDescription : Description,
            Thumbnail = new InstanceThumbnail { Url = Thumbnail ?? string.Empty },
            Languages = Languages,
            Configuration = Configuration with {
                Urls = Configuration.Urls with { Streaming = Urls.StreamingApi },
            },
            Registrations = new InstanceRegistrations { Enabled = Registrations, ApprovalRequired = ApprovalRequired },
            Contact = new InstanceContact { Email = Email, Account = ContactAccount },
            Rules = Rules,
            Pleroma = Pleroma,
        };
}
