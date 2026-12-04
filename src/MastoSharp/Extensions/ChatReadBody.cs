namespace Oire.MastoSharp.Extensions;

/// <summary>The JSON body of <c>POST /api/v1/pleroma/chats/:id/read</c> (<c>{"last_read_id": …}</c>).</summary>
internal sealed record ChatReadBody {
    public required string LastReadId { get; init; }
}
