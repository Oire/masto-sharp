using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>POST /api/v1/admin/canonical_email_blocks</c> and <c>…/test</c>: an
/// address, or for a block the hash of one; the member not given is left out.
/// </summary>
internal sealed record AdminCanonicalEmailBlockBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Email { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CanonicalEmailHash { get; init; }
}
