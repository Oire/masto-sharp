namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST</c> and <c>DELETE /api/v1/domain_blocks</c>: the domain to block or
/// unblock (<c>{"domain": …}</c>).
/// </summary>
internal sealed record DomainBlockBody {
    public string Domain { get; init; } = string.Empty;
}
