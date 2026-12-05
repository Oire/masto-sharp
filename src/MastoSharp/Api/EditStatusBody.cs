using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>PUT /api/v1/statuses/:id</c>, made from <see cref="EditStatusParameters"/>.
/// The content warning, the sensitive flag and the media IDs are always sent, so that an edit
/// clears them on every server; the other members are left out when null.
/// </summary>
internal sealed record EditStatusBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Status { get; init; }

    public string SpoilerText { get; init; } = string.Empty;

    public bool Sensitive { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Language { get; init; }

    public IReadOnlyList<string> MediaIds { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<MediaAttributeBody>? MediaAttributes { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PostStatusPollBody? Poll { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public QuoteApprovalPolicy? QuoteApprovalPolicy { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StatusContentType? ContentType { get; init; }
}
