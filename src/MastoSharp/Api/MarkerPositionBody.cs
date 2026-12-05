namespace Oire.MastoSharp.Api;

/// <summary>One timeline's position in <see cref="SaveMarkersBody"/> (<c>{"last_read_id": …}</c>).</summary>
internal sealed record MarkerPositionBody {
    public required string LastReadId { get; init; }
}
