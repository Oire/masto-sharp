using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The posting defaults in the body of <c>PATCH /api/v1/accounts/update_credentials</c>
/// (<c>source</c>), made from <see cref="UpdateCredentialsParameters"/>; a null member is left out.
/// </summary>
internal sealed record CredentialsSourceBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Privacy { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Sensitive { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? QuotePolicy { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? SpoilerField { get; init; }
}
