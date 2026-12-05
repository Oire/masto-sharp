namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v2/filters/:filter_id/statuses</c>: the status to add to the
/// filter (<c>{"status_id": …}</c>).
/// </summary>
internal sealed record FilterStatusBody {
    public string StatusId { get; init; } = string.Empty;
}
