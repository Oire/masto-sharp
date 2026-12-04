namespace Oire.MastoSharp.Models;

/// <summary>A server's limits on posts (<see cref="InstanceConfiguration.Statuses"/>).</summary>
public sealed record InstanceStatusesConfiguration {
    /// <summary>Gets the most characters a post may have.</summary>
    public int? MaxCharacters { get; init; }

    /// <summary>Gets the most media a post may have.</summary>
    public int? MaxMediaAttachments { get; init; }

    /// <summary>Gets how many characters each link counts as, whatever its length.</summary>
    public int? CharactersReservedPerUrl { get; init; }

    /// <summary>
    /// Gets the post formats the server accepts, as MIME types (glitch-soc, GoToSocial and other servers; not
    /// Mastodon). Empty when the server sent none. <see cref="Servers.ServerInfo.PostFormats"/> reads them.
    /// </summary>
    public IReadOnlyList<string> SupportedMimeTypes { get; init => field = value ?? []; } = [];
}
