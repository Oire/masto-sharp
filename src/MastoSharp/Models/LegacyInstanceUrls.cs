namespace Oire.MastoSharp.Models;

/// <summary>The addresses in the older instance document (<see cref="LegacyInstance.Urls"/>).</summary>
public sealed record LegacyInstanceUrls {
    /// <summary>Gets the streaming API's WebSocket address.</summary>
    public string StreamingApi { get; init => field = value ?? string.Empty; } = string.Empty;
}
