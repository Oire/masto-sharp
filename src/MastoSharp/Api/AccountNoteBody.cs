namespace Oire.MastoSharp.Api;

/// <summary>The JSON body of <c>POST /api/v1/accounts/:id/note</c> (<c>{"comment": …}</c>).</summary>
internal sealed record AccountNoteBody {
    public string Comment { get; init; } = string.Empty;
}
