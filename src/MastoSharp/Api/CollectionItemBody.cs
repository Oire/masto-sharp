namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/collections/:collection_id/items</c>: the account to add
/// (<c>{"account_id": …}</c>).
/// </summary>
internal sealed record CollectionItemBody {
    public string AccountId { get; init; } = string.Empty;
}
