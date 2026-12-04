using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Models;

/// <summary>A server's image at other resolutions (<see cref="InstanceThumbnail.Versions"/>).</summary>
public sealed record InstanceThumbnailVersions {
    /// <summary>Gets the address of the image at its normal resolution (<c>@1x</c>).</summary>
    [JsonPropertyName("@1x")]
    public string? Scale1X { get; init; }

    /// <summary>Gets the address of the image at twice its resolution, for high-density screens (<c>@2x</c>).</summary>
    [JsonPropertyName("@2x")]
    public string? Scale2X { get; init; }
}
