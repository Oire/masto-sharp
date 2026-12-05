namespace Oire.MastoSharp.Api;

/// <summary>The JSON body of a reblog that sets its visibility (<c>{"visibility": …}</c>).</summary>
internal sealed record ReblogBody {
    public Models.StatusVisibility Visibility { get; init; }
}
