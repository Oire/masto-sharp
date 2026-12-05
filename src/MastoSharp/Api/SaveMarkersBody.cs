using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/markers</c>: a position for each timeline to save. A null
/// member is left out, so the server leaves that timeline's marker as it is.
/// </summary>
internal sealed record SaveMarkersBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MarkerPositionBody? Home { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MarkerPositionBody? Notifications { get; init; }
}
