namespace Oire.MastoSharp.Models;

/// <summary>What an Akkoma or Pleroma server says about itself (<see cref="InstancePleroma.Metadata"/>).</summary>
public sealed record InstancePleromaMetadata {
    /// <summary>Gets the features the server names, such as <c>chat</c> or <c>pleroma_emoji_reactions</c>.</summary>
    public IReadOnlyList<string> Features { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the post formats the server accepts, as MIME types. <see cref="Servers.ServerInfo.PostFormats"/> reads
    /// them.
    /// </summary>
    public IReadOnlyList<string> PostFormats { get; init => field = value ?? []; } = [];
}
