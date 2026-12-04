using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>POST /api/v1/admin/domain_allows</c> and
/// <c>POST /api/v1/admin/email_domain_blocks</c>: the domain, and for an e-mail domain whether a
/// sign-up with it waits for approval, left out unless it does.
/// </summary>
internal sealed record AdminDomainBody {
    public string Domain { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AllowWithApproval { get; init; }
}
