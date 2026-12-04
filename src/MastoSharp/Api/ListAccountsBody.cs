namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST</c> and <c>DELETE /api/v1/lists/:id/accounts</c>: the IDs of the
/// accounts to add or remove (<c>{"account_ids": […]}</c>).
/// </summary>
internal sealed record ListAccountsBody {
    public IReadOnlyList<string> AccountIds { get; init; } = [];
}
