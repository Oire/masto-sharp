namespace Oire.MastoSharp.Extensions;

/// <summary>The emoji reaction API a server has, which decides the paths <see cref="ReactionsApi"/> sends.</summary>
internal enum ReactionApiStyle {
    /// <summary>No reaction API the library knows.</summary>
    None,

    /// <summary>
    /// Pleroma's (Akkoma, Pleroma, Mitra): <c>PUT</c> and <c>DELETE
    /// /api/v1/pleroma/statuses/:id/reactions/:emoji</c>, <c>GET /api/v1/pleroma/statuses/:id/reactions</c>.
    /// </summary>
    Pleroma,

    /// <summary>
    /// Fedibird's: <c>PUT /api/v1/statuses/:id/emoji_reactions/:emoji</c>, <c>POST
    /// /api/v1/statuses/:id/emoji_unreaction</c>, <c>GET /api/v1/statuses/:id/emoji_reactioned_by</c>.
    /// </summary>
    Fedibird,

    /// <summary>
    /// Iceshrimp.NET's: <c>POST /api/v1/statuses/:id/react/:emoji</c> and <c>…/unreact/:emoji</c>,
    /// <c>GET /api/v1/statuses/:id/reactions</c>, one item per account.
    /// </summary>
    IceshrimpNet,

    /// <summary>
    /// Sharkey's and Firefish's: <c>POST /api/v1/statuses/:id/react/:emoji</c> and
    /// <c>…/unreact/:emoji</c>, with no list of who reacted.
    /// </summary>
    Sharkey,
}
